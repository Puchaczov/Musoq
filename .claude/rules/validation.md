## Validation

### Validation by Change Impact

Choose validation by the effects of the change, not its file extension or directory. Mixed changes use the combined requirements below. Broaden checks when failures or unresolved impact justify it, and report the checks performed and any limitations.

| Change | Required validation |
|---|---|
| Prose, formatting, links, agent instructions, or reordered unchanged examples | Review the diff; check affected links, anchors, formatting, and example preservation. No solution build or tests are required. |
| Added or changed executable examples | Execute affected examples and compare expected results. Build only what execution requires. |
| Tests or test fixtures only | Build affected test projects and run affected tests. Broaden to affected projects when shared helpers or fixtures change. |
| Tooling, scripts, CI, or build configuration | Run applicable syntax/configuration checks and exercise affected paths. Build or test affected projects when compilation or test execution changes. |
| Production code, dependencies, or configuration affecting runtime behavior | Run focused regression checks, then the Release solution build and full Release solution tests. |
| Release qualification | Preserve all existing release-specific gates. |

Documentation and test-only changes do not require the full solution suite solely because they are located in a production module. Runtime dependency updates and build/configuration changes affecting runtime behavior follow the production-change requirements.

### Manual Testing and Validation Scenarios
- **For production changes, run the full Release solution test suite** after focused regression checks and the Release solution build: `dotnet test src/dotnet/Musoq.sln --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal" --logger "trx"`
- **The test suite validates core functionality** across parsing, semantic analysis, logical/physical planning, IR rendering, compilation, execution, plugins, and schema resolution. Test counts change as the planner grows; use the current command output as authoritative.
- **Keep command output token-friendly**: default to `--nologo --verbosity quiet` and `--logger "console;verbosity=minimal"`; rerun only the narrowed failing test with higher console verbosity when the minimal output is not enough.
- **For targeted testing**, run specific modules:
  ```bash
   # Test parser changes
   dotnet test src/dotnet/Musoq.Parser.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"

   # Test evaluator, planner, renderer, and runtime changes - largest suite
   dotnet test src/dotnet/Musoq.sln --filter "FullyQualifiedName~Musoq.Evaluator.Tests" --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"

   # Test converter and pipeline orchestration changes
   dotnet test src/dotnet/Musoq.Converter.Compilation.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"
   dotnet test src/dotnet/Musoq.Converter.Inspection.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"
   dotnet test src/dotnet/Musoq.Converter.Targets.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"

   # Test schema changes
   dotnet test src/dotnet/Musoq.Schema.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"

   # Test plugins changes
   dotnet test src/dotnet/Musoq.Plugins.Conversions.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"
   dotnet test src/dotnet/Musoq.Plugins.Functions.Tests --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"
  ```

### IR Planner Validation
- **Plan construction tests** live under `src/dotnet/Musoq.Evaluator.Planning.Tests/IR` and cover Expression IR, logical nodes, physical nodes, builders and end-to-end IR pipeline behavior. Renderer tests live under `src/dotnet/Musoq.Evaluator.CodeGeneration.Tests/IR`.
- For planner shape bugs, run the focused IR tests first, then the evaluator suite:
   ```bash
   dotnet test src/dotnet/Musoq.sln --configuration Release --no-build --filter "FullyQualifiedName~Musoq.Evaluator.Tests.IR" --nologo --verbosity quiet --logger "console;verbosity=minimal"
   dotnet test src/dotnet/Musoq.sln --filter "FullyQualifiedName~Musoq.Evaluator.Tests" --configuration Release --no-build --nologo --verbosity quiet --logger "console;verbosity=minimal"
   ```
- If a renderer throws `NotSupportedException` from a pipeline decomposition method, inspect the logical and physical plans before changing code generation.

### Query Engine Validation
- **The system compiles SQL queries through logical and physical plans to executable .NET code**
- **Primary API entry point**: `InstanceCreator.CompileForExecution(query, assemblyName, schemaProvider, loggerResolver)`
- **Validation through existing tests**: The test suite includes hundreds of SQL query scenarios
- **Common usage pattern**:
  ```csharp
  var compiledQuery = InstanceCreator.CompileForExecution(
      "SELECT Name, Count(*) FROM #test.data() GROUP BY Name",
      Guid.NewGuid().ToString(),
      schemaProvider,
      loggerResolver);
  var results = compiledQuery.Run();
  ```

### Build Validation
- **Build succeeds without errors**: All projects compile cleanly in Release configuration
- **NuGet packages are generated**: use `dotnet pack` or the release scripts for distributable modules
- **No build-time dependencies**: Only requires the .NET 10.0.401+ SDK

### Performance and Benchmarks Validation
- **Benchmarks validate functionality**: run `./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Local -Filter '*B01_Scan-execution-Stream-Small*' -Job Dry -InProcess` for a focused execution check. Use `-Job Short` without `-InProcess` for measurements. Local mode builds only benchmarks and dependencies; JSON export is automatic. See the benchmark README for official campaigns and resume.
- **Performance regression testing**: Use benchmarks to measure impact of changes
- **Memory usage validation**: Monitor compilation and execution phases for memory efficiency

### Manual SQL Query Validation Scenarios
After making changes to core components, validate actual SQL functionality:

1. **Basic Query Compilation Test**:
   ```csharp
   // Test that queries compile successfully
   var query = "select 1 from #system.dual()";
   var compiled = InstanceCreator.CompileForExecution(query, Guid.NewGuid().ToString(), schemaProvider, loggerResolver);
   var results = compiled.Run(); // Should execute without errors
   ```

2. **Arithmetic Operations Test**:
   ```sql
   SELECT 1 + 2 * 3 - 4 / 2 FROM #system.dual()
   -- Should return: 5
   ```

3. **String Operations Test**:
   ```sql
   SELECT 'Hello' + ' ' + 'World' FROM #system.dual()
   -- Should return: "Hello World"
   ```

4. **Cross-Format Number Literals** (if parser changes affect literals):
   ```sql
   SELECT 0xFF + 0b101 + 0o77 FROM #system.dual()
   -- Should return: 327 (255 + 5 + 63)
   ```

5. **Test Error Handling**:
   ```sql
   SELECT invalid_function() FROM #system.dual()
   -- Should fail with clear error message
   ```

**For changes affecting query behavior**, test at least one complete query execution to verify the entire pipeline works. An appropriate existing end-to-end test can satisfy this requirement.

## Common Development Tasks

### Building Individual Projects
```bash
# Build specific project
dotnet build src/dotnet/Musoq.Parser --configuration Release --no-restore --nologo --verbosity quiet

# Build project with dependencies
dotnet build src/dotnet/Musoq.Evaluator --configuration Release --no-restore --nologo --verbosity quiet
```

### Running Specific Test Categories
```bash
# Run unit tests only
dotnet test src/dotnet/Musoq.sln --configuration Release --no-build --filter TestCategory=Unit --nologo --verbosity quiet --logger "console;verbosity=minimal"

# Run integration tests
dotnet test src/dotnet/Musoq.sln --configuration Release --no-build --filter TestCategory=Integration --nologo --verbosity quiet --logger "console;verbosity=minimal"

# Run performance tests (takes longer)
dotnet test src/dotnet/Musoq.sln --configuration Release --no-build --filter TestCategory=Performance --nologo --verbosity quiet --logger "console;verbosity=minimal"
```

### Documentation and Examples
- **Architecture documentation**: See [architecture.md](architecture.md) for the query processing pipeline and optimizer ownership model
- **API usage examples**: Reference [README.md](../../README.md), [specs/](../../specs/), and focused tests for current examples
- **Practical examples**: See [README.md](../../README.md) for real-world query examples (git analysis, file processing, etc.)
- **Plugin development**: Examine existing plugins in [src/dotnet/Musoq.Plugins](../../src/dotnet/Musoq.Plugins) directory
- **Specifications**: See [specs/](../../specs/) for detailed specifications (especially [musoq-binary-text-spec.md](../../specs/musoq-binary-text-spec.md) for interpretation schemas)
- **Test examples**: [ArithmeticTests.cs](../../src/dotnet/Musoq.Evaluator.Query.Tests/ArithmeticTests.cs) demonstrates test patterns using `BasicEntityTestBase`
