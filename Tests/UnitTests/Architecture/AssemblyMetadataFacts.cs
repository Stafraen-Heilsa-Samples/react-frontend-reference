using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using FluentAssertions;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Architecture;

/// <summary>
/// The facts a test can assert about a compiled assembly without loading it: the types it defines, what each
/// of those types inherits from, and the string literals its code can use.
/// <para>
/// Everything here is read straight out of the PE file's metadata tables with <see cref="MetadataReader"/>
/// rather than with <c>Assembly.LoadFrom</c> or <c>MetadataLoadContext</c>. The assembly under inspection is
/// not the test's own, and its dependencies do not resolve from the test's output directory:
/// <c>Assembly.LoadFrom(...).GetTypes()</c> would throw <c>ReflectionTypeLoadException</c> and
/// <c>MetadataLoadContext</c> would need a resolver seeded with every dependency.
/// <see cref="MetadataReader"/> needs neither - it resolves nothing - and it ships in the shared framework,
/// so it adds no NuGet dependency to this project.
/// </para>
/// </summary>
/// <param name="assemblyFilePath">Full path of the assembly these facts were read from.</param>
/// <param name="types">Every type defined in the assembly, including nested and compiler generated ones.</param>
/// <param name="userStrings">Every string literal in the assembly's user string (<c>#US</c>) heap.</param>
internal sealed class AssemblyMetadataFacts(
    string assemblyFilePath,
    IReadOnlyList<DefinedTypeFacts> types,
    IReadOnlyList<string> userStrings)
{
    /// <summary>
    /// Full path of the assembly these facts were read from.
    /// </summary>
    public string AssemblyFilePath { get; } = assemblyFilePath;

    /// <summary>
    /// Every type defined in the assembly, including nested types and compiler generated ones.
    /// </summary>
    public IReadOnlyList<DefinedTypeFacts> Types { get; } = types;

    /// <summary>
    /// Every string literal in the assembly's user string (<c>#US</c>) heap. This is the set of literals the
    /// compiled code can actually push onto the stack, so a scheme name or configuration key that is absent
    /// here cannot be named by any code path in the assembly.
    /// </summary>
    public IReadOnlyList<string> UserStrings { get; } = userStrings;

    /// <summary>
    /// Reads the metadata of the assembly at the given path.
    /// </summary>
    /// <param name="assemblyFilePath">Full path of a managed assembly.</param>
    /// <returns>The facts read from that assembly.</returns>
    public static AssemblyMetadataFacts ReadFrom(string assemblyFilePath)
    {
        File.Exists(assemblyFilePath).Should().BeTrue($"'{assemblyFilePath}' must exist for its metadata to be inspected");

        using var stream = File.OpenRead(assemblyFilePath);
        using var peReader = new PEReader(stream);

        peReader.HasMetadata.Should().BeTrue($"'{assemblyFilePath}' must be a managed assembly for this test to be able to inspect it");

        var metadataReader = peReader.GetMetadataReader();

        var types = metadataReader.TypeDefinitions
                                  .Select(handle => ReadTypeFacts(metadataReader, handle))
                                  .ToList();

        return new AssemblyMetadataFacts(assemblyFilePath, types, ReadUserStrings(metadataReader));
    }

    /// <summary>
    /// Finds every type in the assembly with an ancestor - a base type or an implemented interface, at any
    /// depth - whose name the given predicate accepts. Matching is on the ancestor, never on the name of the
    /// type being judged, so renaming a type, moving it to another namespace or nesting it inside another
    /// type does not hide it.
    /// <para>
    /// A predicate rather than a list of names, because a list only ever catches the bases somebody thought
    /// to enumerate: a base class one name away from the list, or one declared in a referenced assembly,
    /// walks straight past it. The names handed to the predicate are namespace-qualified, render nesting as
    /// <c>Outer+Inner</c> and have had their generic arity suffixes removed.
    /// </para>
    /// </summary>
    /// <param name="isMatch">Decides whether one ancestor name is a match.</param>
    /// <returns>The names of the matching types, each with the ancestry it matched through, empty when there
    /// are none.</returns>
    public IReadOnlyList<string> TypesWithAnyAncestorMatching(Func<string, bool> isMatch)
    {
        ArgumentNullException.ThrowIfNull(isMatch);

        return Types.Where(type => type.Ancestors.Any(isMatch))
                    .Select(type => $"{type.Name} (via {string.Join(" -> ", type.Ancestors)})")
                    .ToList();
    }

    /// <summary>
    /// Finds every type in the assembly that inherits from - or implements - any of the given types, anywhere
    /// in its ancestry.
    /// </summary>
    /// <param name="ancestorTypeNames">Namespace-qualified ancestor names, without generic arity suffixes.</param>
    /// <returns>The names of the matching types, empty when there are none.</returns>
    public IReadOnlyList<string> TypesInheritingAnyOf(IReadOnlyCollection<string> ancestorTypeNames)
    {
        ArgumentNullException.ThrowIfNull(ancestorTypeNames);

        return TypesWithAnyAncestorMatching(ancestor => ancestorTypeNames.Contains(ancestor, StringComparer.Ordinal));
    }

    /// <summary>
    /// Finds every string literal in the user string heap that contains the given text.
    /// </summary>
    /// <param name="text">The text to look for.</param>
    /// <returns>The matching literals, empty when there are none.</returns>
    public IReadOnlyList<string> UserStringsContaining(string text)
        => UserStrings.Where(literal => literal.Contains(text, StringComparison.Ordinal)).ToList();

    /// <summary>
    /// Reads one type definition row and resolves its full ancestry.
    /// <para>
    /// Base classes and interfaces are walked alike, and transitively: a bypass could be hidden one level
    /// down behind an innocuous looking intermediate class, and equally behind an innocuous looking
    /// intermediate <em>interface</em> - <c>interface IFoo : IAuthenticationHandler</c> with
    /// <c>class Bypass : IFoo</c> reaches the primitive without ever naming it.
    /// </para>
    /// <para>
    /// Every ancestor is recorded by name whether or not the walk can continue through it. It can only
    /// continue through types defined in this same assembly; a base or interface that lives in another one is
    /// a <c>TypeReference</c>, and resolving that to a definition would mean loading the referenced assembly,
    /// which this deliberately does not do. Its namespace and name are still recorded, because that identity
    /// is what the caller's predicate judges - dropping it would end the chain silently and let anything
    /// deriving from a type outside this assembly pass unseen.
    /// </para>
    /// </summary>
    private static DefinedTypeFacts ReadTypeFacts(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var typeDefinition = reader.GetTypeDefinition(handle);
        var ancestors = new List<string>();
        var recordedNames = new HashSet<string>(StringComparer.Ordinal);
        var visitedDefinitions = new HashSet<int> { MetadataTokens.GetToken(handle) };

        var pending = new Queue<TypeDefinition>();
        pending.Enqueue(typeDefinition);

        while (pending.Count > 0)
        {
            var current = pending.Dequeue();

            foreach (var interfaceImplementationHandle in current.GetInterfaceImplementations())
            {
                var interfaceImplementation = reader.GetInterfaceImplementation(interfaceImplementationHandle);
                RecordAncestor(reader, interfaceImplementation.Interface, ancestors, recordedNames, visitedDefinitions, pending);
            }

            if (!current.BaseType.IsNil)
            {
                RecordAncestor(reader, current.BaseType, ancestors, recordedNames, visitedDefinitions, pending);
            }
        }

        return new DefinedTypeFacts(GetFullName(reader, typeDefinition), ancestors);
    }

    /// <summary>
    /// Records the identity of one ancestor - a base type or an implemented interface - and queues it for the
    /// walk to continue through when, and only when, it is defined in this same assembly.
    /// </summary>
    private static void RecordAncestor(
        MetadataReader reader,
        EntityHandle handle,
        List<string> ancestors,
        HashSet<string> recordedNames,
        HashSet<int> visitedDefinitions,
        Queue<TypeDefinition> pending)
    {
        // All three handle kinds a base type or interface can have are named here: a TypeDefinition in this
        // assembly, a TypeReference into another one, and a TypeSpecification, which is what a generic
        // instantiation such as SignInAuthenticationHandler<AuthenticationSchemeOptions> is encoded as.
        var name = ResolveTypeName(reader, handle);
        if (name is not null && recordedNames.Add(name))
        {
            ancestors.Add(name);
        }

        var definitionHandle = ResolveToTypeDefinition(reader, handle);
        if (!definitionHandle.IsNil && visitedDefinitions.Add(MetadataTokens.GetToken(definitionHandle)))
        {
            pending.Enqueue(reader.GetTypeDefinition(definitionHandle));
        }
    }

    /// <summary>
    /// Builds the namespace-qualified name of a defined type. Nested types are rendered as
    /// <c>Namespace.Outer+Inner</c>; taking only the type definition row's own name and namespace - which is
    /// empty for a nested type - would let a bypass hide simply by being nested inside another class.
    /// </summary>
    private static string GetFullName(MetadataReader reader, TypeDefinition typeDefinition)
    {
        var name = reader.GetString(typeDefinition.Name);

        if (typeDefinition.IsNested)
        {
            var declaringType = reader.GetTypeDefinition(typeDefinition.GetDeclaringType());
            return $"{GetFullName(reader, declaringType)}+{name}";
        }

        var typeNamespace = reader.GetString(typeDefinition.Namespace);
        return string.IsNullOrEmpty(typeNamespace) ? name : $"{typeNamespace}.{name}";
    }

    /// <summary>
    /// Resolves the name of whatever a base type or interface handle points at, with any generic arity
    /// suffix removed so that <c>AuthenticationHandler`1</c> is reported as <c>AuthenticationHandler</c>.
    /// </summary>
    private static string? ResolveTypeName(MetadataReader reader, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
                return StripGenericArity(GetFullName(reader, reader.GetTypeDefinition((TypeDefinitionHandle)handle)));

            case HandleKind.TypeReference:
                return StripGenericArity(GetFullName(reader, reader.GetTypeReference((TypeReferenceHandle)handle)));

            case HandleKind.TypeSpecification:
                // A generic instantiation such as AuthenticationHandler<AuthenticationSchemeOptions> is a
                // TypeSpec, not a TypeRef. This is the shape the real handler's base type has, so skipping
                // it would leave the assertion blind to exactly the case it exists to catch.
                var specification = ResolveTypeSpecification(reader, (TypeSpecificationHandle)handle);
                return specification.IsNil ? null : ResolveTypeName(reader, specification);

            default:
                return null;
        }
    }

    /// <summary>
    /// Builds the namespace-qualified name of a referenced type, including the <c>Outer+Inner</c> form for a
    /// type nested inside another referenced type.
    /// </summary>
    private static string GetFullName(MetadataReader reader, TypeReference typeReference)
    {
        var name = reader.GetString(typeReference.Name);

        if (typeReference.ResolutionScope.Kind == HandleKind.TypeReference)
        {
            var declaringType = reader.GetTypeReference((TypeReferenceHandle)typeReference.ResolutionScope);
            return $"{GetFullName(reader, declaringType)}+{name}";
        }

        var typeNamespace = reader.GetString(typeReference.Namespace);
        return string.IsNullOrEmpty(typeNamespace) ? name : $"{typeNamespace}.{name}";
    }

    /// <summary>
    /// Unwraps a type specification signature to the type definition or reference it is built on. Only the
    /// forms that can legally appear as a base type or an implemented interface are unwrapped: a generic
    /// instantiation, or a plain class or value type.
    /// </summary>
    private static EntityHandle ResolveTypeSpecification(MetadataReader reader, TypeSpecificationHandle handle)
    {
        const byte ElementTypeValueType = 0x11;
        const byte ElementTypeClass = 0x12;
        const byte ElementTypeGenericInstantiation = 0x15;

        var blobReader = reader.GetBlobReader(reader.GetTypeSpecification(handle).Signature);
        if (blobReader.RemainingBytes == 0)
        {
            return default;
        }

        var elementType = blobReader.ReadByte();
        if (elementType == ElementTypeGenericInstantiation)
        {
            if (blobReader.RemainingBytes == 0)
            {
                return default;
            }

            // The generic type definition follows the ELEMENT_TYPE_CLASS / ELEMENT_TYPE_VALUETYPE marker.
            blobReader.ReadByte();
            return blobReader.ReadTypeHandle();
        }

        if (elementType is ElementTypeClass or ElementTypeValueType)
        {
            return blobReader.ReadTypeHandle();
        }

        return default;
    }

    /// <summary>
    /// Resolves a base type or interface handle to a type definition in this same assembly, or nil when it
    /// lives in another assembly and the walk therefore cannot be continued through it. Nil here only ends
    /// the walk; the ancestor's own namespace and name have already been recorded by
    /// <see cref="RecordAncestor"/>, which is what makes the end of the chain visible rather than silent.
    /// </summary>
    private static TypeDefinitionHandle ResolveToTypeDefinition(MetadataReader reader, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
                return (TypeDefinitionHandle)handle;

            case HandleKind.TypeSpecification:
                var specification = ResolveTypeSpecification(reader, (TypeSpecificationHandle)handle);
                return specification.Kind == HandleKind.TypeDefinition ? (TypeDefinitionHandle)specification : default;

            default:
                return default;
        }
    }

    /// <summary>
    /// Removes the <c>`n</c> generic arity suffix from every segment of a type name.
    /// </summary>
    private static string StripGenericArity(string name)
    {
        if (!name.Contains('`', StringComparison.Ordinal))
        {
            return name;
        }

        var segments = name.Split('+');
        for (var index = 0; index < segments.Length; index++)
        {
            var tick = segments[index].IndexOf('`', StringComparison.Ordinal);
            if (tick >= 0)
            {
                segments[index] = segments[index][..tick];
            }
        }

        return string.Join('+', segments);
    }

    /// <summary>
    /// Walks the user string (<c>#US</c>) heap from end to end. There is no enumerator for this heap in
    /// <see cref="MetadataReader"/>, so the walk steps over each entry by its own encoded size: the heap
    /// begins with a single empty blob, and every entry after it is a compressed length followed by that
    /// many bytes, being the UTF-16 characters plus one terminal byte.
    /// </summary>
    private static IReadOnlyList<string> ReadUserStrings(MetadataReader reader)
    {
        var literals = new List<string>();
        var heapSize = reader.GetHeapSize(HeapIndex.UserString);

        // Offset 0 is the empty blob that every #US heap starts with, and it is one byte long.
        var offset = 1;
        while (offset < heapSize)
        {
            var literal = reader.GetUserString(MetadataTokens.UserStringHandle(offset));
            literals.Add(literal);

            var blobLength = (literal.Length * 2) + 1;
            var compressedLengthSize = blobLength < 0x80 ? 1 : blobLength < 0x4000 ? 2 : 4;
            offset += compressedLengthSize + blobLength;
        }

        return literals;
    }
}

/// <summary>
/// One type definition row and everything it inherits from.
/// </summary>
/// <param name="name">Namespace-qualified name of the type, nested types rendered as <c>Outer+Inner</c>.</param>
/// <param name="ancestors">Every base type and interface reached by walking the type's inheritance chain,
/// through base classes and interfaces alike, with generic arity suffixes removed.</param>
internal sealed class DefinedTypeFacts(string name, IReadOnlyList<string> ancestors)
{
    /// <summary>
    /// Namespace-qualified name of the type, nested types rendered as <c>Outer+Inner</c>.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// The type's simple name, without namespace, declaring types or generic arity.
    /// </summary>
    public string SimpleName { get; } = name.Split('.', '+')[^1].Split('`')[0];

    /// <summary>
    /// Every base type and interface reached by walking the type's inheritance chain, through base classes
    /// and interfaces alike.
    /// </summary>
    public IReadOnlyList<string> Ancestors { get; } = ancestors;
}
