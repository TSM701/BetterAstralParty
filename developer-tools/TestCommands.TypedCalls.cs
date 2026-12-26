using Mono.Cecil;
using Mono.Cecil.Cil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    // The value types of every typed RuntimeObject call (Call, Result, CallPointer, Set, SetField) against the native members of that name. An int where
    // the game wants a float compiles and throws in game (SetSize(columns * cell, ...), found by a reviewer 2026-12-25). A net, no proof: it goes
    // by name and count over all native types, not by the receiver's, and leaves out names with a generic member, members of other assemblies
    // and the params form of Call (three values or more).
    private static void TypedCalls(AssemblyDefinition plugin, AssemblyDefinition native)
    {
        static string Name(TypeReference type)
        {
            if (!type.IsValueType || type.IsPrimitive || type is GenericInstanceType || type.FullName is "UnityEngine.Color" or "UnityEngine.Vector2" or "UnityEngine.Vector3" or "UnityEngine.Quaternion" or "UnityEngine.Rect") return type.FullName;
            try { return type.Resolve() is { IsEnum: true } value ? value.Fields.First(field => !field.IsStatic).FieldType.FullName : type.FullName; }
            catch (AssemblyResolutionException) { return "?"; } // Perhaps an enum of another assembly, which takes an int.
        }
        var takes = new Dictionary<(string, int), List<TypeReference[]>>();
        void Add(string name, TypeReference[] types)
        { if (!takes.TryGetValue((name, types.Length), out var known)) takes[(name, types.Length)] = known = new(); known.Add(types); }
        foreach (var type in native.MainModule.GetTypes())
        {
            foreach (var method in type.Methods) Add(method.Name, method.Parameters.Select(parameter => parameter.ParameterType).ToArray());
            foreach (var field in type.Fields) Add("." + field.Name, new[] { field.FieldType });
        }
        int read = 0, unread = 0;
        foreach (var type in plugin.MainModule.GetTypes()) foreach (var method in type.Methods.Where(method => method.HasBody))
        {
            var il = method.Body.Instructions;
            for (var n = 0; n < il.Count; n++)
            {
                if (il[n].Operand is not GenericInstanceMethod { Name: "Call" or "Result" or "CallPointer" or "Set" or "SetField" } call || call.DeclaringType.Name != "RuntimeObject"
                    || call.Parameters.Count < 2 || call.GenericArguments.Any(argument => argument is GenericParameter)) continue;
                if (PushedFirst(il, n, call.Parameters.Count) is not { } name) { unread++; continue; }
                read++;
                var values = call.Parameters.Skip(1).Select(parameter => parameter.ParameterType is GenericParameter generic ? call.GenericArguments[generic.Position].FullName : null).ToArray();
                var key = call.Name switch { "Set" => "set_" + name, "SetField" => "." + name, _ => name };
                if (values.Any(value => value?.EndsWith(".NullableRect", StringComparison.Ordinal) == true) || !takes.TryGetValue((key, values.Length), out var members)
                    || members.Any(types => types.Any(taken => taken.ContainsGenericParameter))) continue;
                Check(members.Any(types => values.Zip(types).All(pair => pair.First == null || Name(pair.Second) is var taken && (taken == "?" || taken == pair.First))),
                    $"Typed call as the game declares it: {type.Name}.{method.Name} {key}({string.Join(", ", values)})");
            }
        }
        // Seven names are chosen at run time (a loop over names, a conditional name); a jump means the walk below no longer reads the compiler's code.
        Check(read > 1500 && unread < 30, $"Typed calls read from the compiled mod: {read}, names not read {unread}");
    }

    // The string pushed `count` values before a call: back over the instructions, past the other half of a ?: by the branch that leads around it.
    private static string? PushedFirst(Mono.Collections.Generic.Collection<Instruction> il, int call, int count)
    {
        for (var at = call; count > 0 && at > 0;)
        {
            if (il[at - 1].OpCode.Code is Code.Br or Code.Br_S)
            {
                var target = il[at]; var from = il.FirstOrDefault(instruction => instruction.Operand == target);
                if (from == null || il.IndexOf(from) is var index && index >= at) return null;
                at = index;
            }
            else at--;
            var (pop, push) = Stack(il[at]);
            if (count == 1 && push > 0) return il[at].Operand as string;
            count += pop - push;
        }
        return null;
    }

    private static (int Pop, int Push) Stack(Instruction instruction)
    {
        var code = instruction.OpCode;
        if (instruction.Operand is MethodReference method && code.Code is (Code.Call or Code.Callvirt or Code.Newobj))
            return (method.Parameters.Count + (method.HasThis && code.Code != Code.Newobj ? 1 : 0), code.Code == Code.Newobj || method.ReturnType.FullName != "System.Void" ? 1 : 0);
        return (code.StackBehaviourPop switch
        {
            StackBehaviour.Pop0 or StackBehaviour.PopAll or StackBehaviour.Varpop => 0,
            StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
            StackBehaviour.Popref_popi_popi or StackBehaviour.Popref_popi_popi8 or StackBehaviour.Popref_popi_popr4 or StackBehaviour.Popref_popi_popr8 or StackBehaviour.Popref_popi_popref or StackBehaviour.Popi_popi_popi => 3,
            _ => 2
        }, code.StackBehaviourPush switch { StackBehaviour.Push0 => 0, StackBehaviour.Push1_push1 => 2, _ => 1 });
    }
}
