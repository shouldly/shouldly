using System.Reflection;
using System.Reflection.Emit;

namespace Shouldly.Tests.TestHelpers;

/// <summary>Makes types at run time, as proxy libraries do.</summary>
internal static class RuntimeType
{
    /// <summary>A class that derives from <paramref name="baseType"/> and adds a public property.</summary>
    public static Type Deriving(Type baseType, string name, string propertyName, Type propertyType)
    {
        var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run).DefineDynamicModule(name);
        var type = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Class, baseType);
        type.DefineDefaultConstructor(MethodAttributes.Public);

        var field = type.DefineField("_value", propertyType, FieldAttributes.Private);
        var property = type.DefineProperty(propertyName, PropertyAttributes.None, propertyType, null);

        var getter = type.DefineMethod("get_" + propertyName, MethodAttributes.Public | MethodAttributes.SpecialName, propertyType, Type.EmptyTypes);
        var il = getter.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, field);
        il.Emit(OpCodes.Ret);
        property.SetGetMethod(getter);

        var setter = type.DefineMethod("set_" + propertyName, MethodAttributes.Public | MethodAttributes.SpecialName, typeof(void), [propertyType]);
        il = setter.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Stfld, field);
        il.Emit(OpCodes.Ret);
        property.SetSetMethod(setter);

        return type.CreateTypeInfo()!.AsType();
    }

    public static object Create(Type type, string propertyName, object value)
    {
        var instance = Activator.CreateInstance(type)!;
        type.GetProperty(propertyName)!.SetValue(instance, value);
        return instance;
    }
}
