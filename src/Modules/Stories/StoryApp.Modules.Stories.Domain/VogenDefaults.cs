using Vogen;

// Every id implements Vogen's IVogen<TSelf, TPrimitive>, so storage can convert all ids with one generic converter
// (GuidIdConverter in Infrastructure) and Domain needs no EF Core.
[assembly: VogenDefaults(staticAbstractsGeneration:
    StaticAbstractsGeneration.FactoryMethods
    | StaticAbstractsGeneration.InstanceMethodsAndProperties
    | StaticAbstractsGeneration.InstancesHaveInterfaceDefinition)]
