#nullable enable
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
namespace BetterAstralParty.Updating
{
    // A game folder moved to another drive gets a new identity and its update folder loses its private access rights, so the
    // game start, Install, Uninstall and Force-Uninstall all refused the records made in the old place (reproduced 2026-12-04).
    // Those records can never be verified or resumed again, so they go; the receipt keeps its content and is bound to the new
    // place last, which lets a cut-off run start over. The installed files are still checked against the receipt's hashes.
    internal static class MovedGame
    {
        internal static bool Settle(string gameRoot)
        {
            using (var fence = new WindowsFileFence(gameRoot)) {
                var receipt = Read(fence, InstallReceipt.Path); var water = Read(fence, UpdateTransaction.HighWaterPath);
                ReceiptChannelState? channels = null;
                if (receipt != null) try { channels = InstallReceipt.Parse(receipt).Channels; } catch (ApplySafetyException) { } // Damaged or 1.3.x.
                var old = channels != null ? channels.Root : water == null ? "" : Regex.Match(Encoding.ASCII.GetString(water), @"\nroot=([0-9A-F]{8}:[0-9A-F]{16})\n").Groups[1].Value;
                if (old == "" || old == fence.RootIdentity.Text) return false;
                var work = WindowsPath.ForIo(fence.Full(UpdateWorkPath.Root));
                if (Directory.Exists(work)) Directory.Delete(work, true);
                foreach (var path in new[] { UpdateTransaction.HighWaterPath, UpdateFaults.OperationPath, UpdateFaults.SaveFailurePath, UpdateFaults.FailurePath })
                    try { using (var file = fence.OpenFile(path, true)) file.RemoveOrdinaryRecoveryTarget(path); }
                    catch (ApplySafetyException error) when (error.NativeError == 2) { }
                if (channels != null) using (var file = fence.OpenFile(InstallReceipt.Path, true)) {
                    // Both identities have one fixed length, so the receipt is overwritten in place.
                    var moved = System.Convert.ToBase64String(Encoding.ASCII.GetBytes(channels.Text().Replace("root=" + old, "root=" + fence.RootIdentity.Text)));
                    var bytes = Encoding.ASCII.GetBytes(Encoding.ASCII.GetString(receipt!).Replace(channels.Encoded, moved));
                    file.Stream.Position = 0; file.Stream.Write(bytes, 0, bytes.Length); file.Flush();
                }
                return true;
            }
        }
        private static byte[]? Read(WindowsFileFence fence, string path)
        {
            try { using (var file = fence.OpenFile(path)) return UpdateTicket.Read(file, 16384); }
            catch (ApplySafetyException error) when (error.NativeError == 2) { return null; }
        }
    }
}
