namespace AngleSharp.Wasm.Tests;

using AngleSharp.Attributes;
using AngleSharp.Dom;
using AngleSharp.Scripting;
using AngleSharp.Wasm.Dom;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

/// <summary>
/// Runs the generated <see cref="WasmDom.Register"/> against a recording registry, so the
/// surface a scripting engine sees through the generated registration is checked without one.
/// </summary>
[TestFixture]
public sealed class WasmDomRegistrationTests
{
    // (module
    //   (import "env" "log" (func (param i32)))
    //   (memory (export "memory") 1)
    //   (func (export "run")))
    private static readonly byte[] ImportExportModule =
    {
        0x00, 0x61, 0x73, 0x6D,
        0x01, 0x00, 0x00, 0x00,
        // type section: [ (i32) -> (), () -> () ]
        0x01, 0x08, 0x02, 0x60, 0x01, 0x7F, 0x00, 0x60, 0x00, 0x00,
        // import section: "env" "log" func type 0
        0x02, 0x0B, 0x01, 0x03, 0x65, 0x6E, 0x76, 0x03, 0x6C, 0x6F, 0x67, 0x00, 0x00,
        // function section: one function of type 1
        0x03, 0x02, 0x01, 0x01,
        // memory section: min 1
        0x05, 0x03, 0x01, 0x00, 0x01,
        // export section: "memory" memory 0, "run" func 1
        0x07, 0x10, 0x02,
        0x06, 0x6D, 0x65, 0x6D, 0x6F, 0x72, 0x79, 0x02, 0x00,
        0x03, 0x72, 0x75, 0x6E, 0x00, 0x01,
        // code section: empty body
        0x0A, 0x04, 0x01, 0x02, 0x00, 0x0B,
    };

    [Test]
    public async Task GeneratedRegistrationExposesModuleImportDescriptors()
    {
        var registry = Record();
        var imports = WasmJsModule.Imports(await CompileAsync());

        var projected = imports.Select(i => registry.Get(i, "module") + "." + registry.Get(i, "name") + ":" + registry.Get(i, "kind"));

        Assert.That(projected, Is.EqualTo(new[] { "env.log:function" }));
        Assert.That(registry.Types[typeof(WasmModuleImportDescriptor)].Name, Is.EqualTo("ModuleImportDescriptor"));
        Assert.That(registry.Types[typeof(WasmModuleImportDescriptor)].HasInterfaceObject, Is.False);
    }

    [Test]
    public async Task GeneratedRegistrationExposesModuleExportDescriptors()
    {
        var registry = Record();
        var exports = WasmJsModule.Exports(await CompileAsync());

        var projected = exports.Select(e => registry.Get(e, "name") + ":" + registry.Get(e, "kind"));

        Assert.That(projected, Is.EqualTo(new[] { "memory:memory", "run:function" }));
        Assert.That(registry.Types[typeof(WasmModuleExportDescriptor)].Name, Is.EqualTo("ModuleExportDescriptor"));
        Assert.That(registry.Types[typeof(WasmModuleExportDescriptor)].HasInterfaceObject, Is.False);
    }

    [Test]
    public void GeneratedRegistrationDeclaresEveryPublicTypeWithDomMembers()
    {
        var registry = Record();
        var missing = typeof(WasmDom).Assembly.GetExportedTypes()
            .Where(t => t.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Any(m => m.GetCustomAttribute<DomNameAttribute>() is not null))
            .Where(t => !IsInputDictionary(t))
            .Where(t => !registry.Types.ContainsKey(t) && !registry.Namespaces.Contains(t.GetCustomAttribute<DomNameAttribute>()?.OfficialName ?? string.Empty))
            .Select(t => t.FullName)
            .ToArray();

        Assert.That(missing, Is.Empty, "public types with DOM members that the generated registration does not declare");
    }

    // A dictionary scripts only pass in (WasmCompileOptions) is filled from a plain object
    // through its settable DOM properties and needs no registration (the rule of ASDOM004).
    private static bool IsInputDictionary(Type type) =>
        type.IsClass && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null &&
        type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<DomNameAttribute>() is not null)
            .All(m => m is PropertyInfo { SetMethod.IsPublic: true } property && !property.SetMethod!.IsStatic);

    private static RecordingRegistry Record()
    {
        var registry = new RecordingRegistry();
        WasmDom.Register(registry);
        return registry;
    }

    private static async Task<WasmJsModule> CompileAsync()
    {
        var context = BrowsingContext.New(Configuration.Default.WithWasm());
        var document = await context.OpenNewAsync();
        return WebAssembly.Compile(document.DefaultView!, ImportExportModule);
    }

    private sealed class RegisteredType
    {
        public RegisteredType(string name) => Name = name;

        public string Name { get; }

        public bool HasInterfaceObject { get; set; } = true;

        public Dictionary<string, Func<object, object?>> Properties { get; } = new();
    }

    private sealed class RecordingRegistry : DomRegistry
    {
        public Dictionary<Type, RegisteredType> Types { get; } = new();

        public HashSet<string> Namespaces { get; } = new();

        public object? Get(object target, string property)
        {
            Assert.That(Types.TryGetValue(target.GetType(), out var type), Is.True, $"{target.GetType().Name} is not registered");
            Assert.That(type!.Properties.TryGetValue(property, out var getter), Is.True, $"{type.Name}.{property} is not registered");
            return getter!(target);
        }

        public override DomTypeRegistration<T> Type<T>(string name)
        {
            var type = new RegisteredType(name);
            Types[typeof(T)] = type;
            return new TypeRecorder<T>(type);
        }

        public override DomTypeRegistration<T> Mixin<T>(string name) => Type<T>(name);

        public override DomConstantsRegistration Constants(string name) => new ConstantsRecorder();

        public override DomLiteralsRegistration<TEnum> Literals<TEnum>() => new LiteralsRecorder<TEnum>();

        public override DomNamespaceRegistration Namespace(string name)
        {
            Namespaces.Add(name);
            return new NamespaceRecorder();
        }

        public override void ConstructorFunction<T>(string name, Func<DomArguments, T> create, int length = 0) { }

        public override void Instance(string name, Func<IWindow, object?> create) { }
    }

    private sealed class TypeRecorder<T> : DomTypeRegistration<T> where T : class
    {
        private readonly RegisteredType _type;

        public TypeRecorder(RegisteredType type) => _type = type;

        public override DomTypeRegistration<T> Property<TValue>(string name, Func<T, TValue> getter, Action<T, TValue>? setter = null, DomPropertyFlags flags = DomPropertyFlags.None)
        {
            _type.Properties[name] = t => getter((T)t);
            return this;
        }

        public override DomTypeRegistration<T> WithoutInterfaceObject()
        {
            _type.HasInterfaceObject = false;
            return this;
        }

        public override DomTypeRegistration<T> Inherits<TBase>() => this;
        public override DomTypeRegistration<T> Includes<TMixin>() => this;
        public override DomTypeRegistration<T> InNamespace(string name) => this;
        public override DomTypeRegistration<T> Alias(string name) => this;
        public override DomTypeRegistration<T> Constructor(Func<DomArguments, T> create, int length = 0) => this;
        public override DomTypeRegistration<T> Constructor(Func<DomArguments, T> create, DomSignature signature) => this;
        public override DomTypeRegistration<T> ForwardingProperty<TValue>(string name, Func<T, TValue> getter, string forwardTo) => this;
        public override DomTypeRegistration<T> Method(string name, Func<T, DomArguments, object?> invoke, int length = 0) => this;
        public override DomTypeRegistration<T> Method(string name, Action<T, DomArguments> invoke, int length = 0) => this;
        public override DomTypeRegistration<T> Method(string name, Func<T, DomArguments, object?> invoke, DomSignature signature) => this;
        public override DomTypeRegistration<T> Method(string name, Action<T, DomArguments> invoke, DomSignature signature) => this;
        public override DomTypeRegistration<T> EventHandler(string name, Action<T, DomEventHandler> add, Action<T, DomEventHandler> remove) => this;
        public override DomTypeRegistration<T> Constant(string name, double value) => this;
        public override DomTypeRegistration<T> Static(string name, Func<DomArguments, object?> invoke, int length = 0) => this;
        public override DomTypeRegistration<T> Static(string name, Func<DomArguments, object?> invoke, DomSignature signature) => this;
        public override DomTypeRegistration<T> StaticProperty<TValue>(string name, Func<TValue> getter, Action<TValue>? setter = null) => this;
        public override DomTypeRegistration<T> StaticProperty<TValue>(string name, Func<IWindow, TValue> getter, Action<IWindow, TValue>? setter = null) => this;
        public override DomTypeRegistration<T> Indexer(Func<T, int, object?> getter) => this;
        public override DomTypeRegistration<T> Collection(Func<T, int> length, Func<T, int, object?> item) => this;
        public override DomTypeRegistration<T> NamedIndexer<TValue>(Func<T, string, TValue> getter, Action<T, string, TValue>? setter = null) => this;
    }

    private sealed class NamespaceRecorder : DomNamespaceRegistration
    {
        public override DomNamespaceRegistration Static(string name, Func<DomArguments, object?> invoke, int length = 0) => this;
        public override DomNamespaceRegistration Static(string name, Func<DomArguments, object?> invoke, DomSignature signature) => this;
        public override DomNamespaceRegistration StaticProperty<TValue>(string name, Func<TValue> getter, Action<TValue>? setter = null) => this;
        public override DomNamespaceRegistration StaticProperty<TValue>(string name, Func<IWindow, TValue> getter, Action<IWindow, TValue>? setter = null) => this;
        public override DomNamespaceRegistration Constant(string name, double value) => this;
    }

    private sealed class ConstantsRecorder : DomConstantsRegistration
    {
        public override DomConstantsRegistration Constant(string name, double value) => this;
    }

    private sealed class LiteralsRecorder<TEnum> : DomLiteralsRegistration<TEnum> where TEnum : struct, Enum
    {
        public override DomLiteralsRegistration<TEnum> Literal(TEnum value, string literal) => this;
    }
}
