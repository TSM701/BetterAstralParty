#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
#if NET6_0_OR_GREATER
using System.Text.Json;
#endif

namespace BetterAstralParty.Updating
{
    // The signed public scope is immutable; GitHub's current release classification is not.
    internal static class PublicReleaseEligibility
    {
        internal const int MaxRepositoryBytes = 32768, MaxReleaseBytes = 1024 * 1024;
        internal static bool Applies(UpdateContext context) => ReleaseFeedPolicy.IsPublicChannel(context.Channel) && context.RepositoryId > 0;
        internal static Uri RepositoryEndpoint(UpdateContext context) => new Uri("https://api.github.com/repos/" + context.Repository);
        internal static Uri ReleaseEndpoint(UpdateContext context) => new Uri(RepositoryEndpoint(context) + "/releases/" + context.ReleaseId.ToString(CultureInfo.InvariantCulture));
        private static InvalidDataException Bad() => new InvalidDataException("Invalid public release eligibility metadata");
#if NET6_0_OR_GREATER
        private static object? Convert(JsonElement item, ref int count)
        {
            if (++count > 50000) throw Bad();
            if (item.ValueKind == JsonValueKind.Object) {
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (var field in item.EnumerateObject()) {
                    if (result.Count >= 256 || result.ContainsKey(field.Name)) throw Bad();
                    result.Add(field.Name, Convert(field.Value, ref count)!);
                }
                return result;
            }
            if (item.ValueKind == JsonValueKind.Array) {
                var result = new List<object?>(); foreach (var value in item.EnumerateArray()) result.Add(Convert(value, ref count)); return result.ToArray();
            }
            if (item.ValueKind == JsonValueKind.String) return item.GetString();
            if (item.ValueKind == JsonValueKind.True || item.ValueKind == JsonValueKind.False) return item.GetBoolean();
            if (item.ValueKind == JsonValueKind.Number) {
                if (item.TryGetInt64(out var integer)) return integer;
                return item.GetDouble();
            }
            if (item.ValueKind == JsonValueKind.Null) return null;
            throw Bad();
        }
#endif
        private static Dictionary<string, object> Read(byte[] bytes, int limit)
        {
            if (bytes.Length == 0 || bytes.Length > limit) throw Bad();
#if NET6_0_OR_GREATER
            using var json = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 }); var count = 0;
            return Convert(json.RootElement, ref count) as Dictionary<string, object> ?? throw Bad();
#else
            return MaintenanceJsonReader.Object(MaintenanceJsonReader.Read(bytes, limit));
#endif
        }
        private static object? Get(Dictionary<string, object> value, string key) => value.TryGetValue(key, out var field) ? field : throw Bad();
        private static string Text(Dictionary<string, object> value, string key, int limit) => Get(value, key) is string text && text.Length <= limit ? text : throw Bad();
        private static bool Flag(Dictionary<string, object> value, string key) => Get(value, key) is bool flag ? flag : throw Bad();
        private static long Id(Dictionary<string, object> value, string key)
        {
            var field = Get(value, key); var number = field is long wide ? wide : field is int small ? small : 0;
            return number > 0 ? number : throw Bad();
        }
        internal static void Repository(byte[] bytes, UpdateContext context)
        {
            if (!Applies(context) || context.Repository != ReleaseFeedPolicy.StableRepository) throw Bad();
            var item = Read(bytes, MaxRepositoryBytes);
            if (Id(item, "id") != context.RepositoryId || !string.Equals(Text(item, "full_name", 256), context.Repository, StringComparison.OrdinalIgnoreCase) || Flag(item, "private")) throw Bad();
        }
        internal static bool Release(byte[] bytes, UpdateContext context, VerifiedUpdateDescriptor descriptor, long descriptorAsset = 0, long signatureAsset = 0)
        {
            if (!Applies(context) || descriptor.Repository != context.Repository || descriptor.RepositoryId != context.RepositoryId || descriptor.ReleaseId != context.ReleaseId
                || descriptor.AssetId != context.AssetId || !descriptor.AllowsChannel(context.Channel)) throw Bad();
            var item = Read(bytes, MaxReleaseBytes); var tag = Text(item, "tag_name", 128);
            if (Id(item, "id") != context.ReleaseId || UpdateVersion.Parse(tag).Tag != UpdateVersion.Parse(context.ReleaseTag).Tag
                || UpdateVersion.Parse(tag).Tag != descriptor.Version) throw Bad();
            if (!(Get(item, "assets") is object[] assets) || assets.Length > 32) throw Bad();
            var ids = new HashSet<long>(); var names = new HashSet<string>(StringComparer.Ordinal); long zip = 0, manifest = 0, signature = 0;
            foreach (var raw in assets) {
                var asset = raw as Dictionary<string, object> ?? throw Bad(); var name = Text(asset, "name", 256); var id = Id(asset, "id");
                if (!ids.Add(id) || !names.Add(name)) throw Bad();
                if (name == descriptor.AssetName) zip = id;
                else if (name == ReleaseFeedPolicy.UpdateManifestAsset) manifest = id;
                else if (name == ReleaseFeedPolicy.UpdateSignatureAsset) signature = id;
            }
            if (zip != descriptor.AssetId || manifest == 0 || signature == 0 || descriptorAsset != 0 && manifest != descriptorAsset || signatureAsset != 0 && signature != signatureAsset) throw Bad();
            var flagged = Flag(item, "prerelease");
            return !Flag(item, "draft") && ReleaseFeedPolicy.For(context.Channel).Delivers(flagged)
                && (context.Channel == "Beta" || flagged && context.Channel == "PreRelease" || !UpdateVersion.Parse(tag).IsPrerelease);
        }
    }
}
