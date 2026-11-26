using System.Configuration;
using JEO3.Code;
using JEO3.Engine;
using JEO3.Generation;
using JEO3.Generation.Models;
using JEO3.Orm;
using JEO3.Providers;
using JEO3.Sales;

namespace JEO3.Console
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Get Provider
            var baseProv = ConfigurationManager.ConnectionStrings[1].ToDatabaseProvider() ?? throw new Exception("Connection string not found.");

            var model = OrmModel.FromTypes(typeof(SalesOrderDetail));
            var reader = new EntityReader(baseProv, model, new OrmOptions() { Dialect = SqlDialect.For(DatabaseProviderType.MSSQL), SchemaOverride = "JEO3" });
            var entities = await reader.GetById<SalesOrderDetail, int>(1, new LoadOptions() { MaxDepth = 20, MaxEntities = 99999, Traversal = OrmTraversal.All });


            //var scanner = new GraphMetadataScanner();
            //var types = scanner.ScanRootType(typeof(SalesOrderDetail), RelationTraversalMode.All, 12);
            //var tracker = new GraphDiagramGenerator().Generate(types.FirstOrDefault(), new GraphTraversalOptions());
            //var models = await MiniOrm.GetClrInstances<SalesOrderDetail>(baseProv, tracker, AdventureworksQuery.Query);

            // Create Context
            var ctx = await DatabaseContextFactory.GetContext(baseProv);

            // Get Query Generation Results
            var options = QueryGenerationOptions.GetDefaultGenerationOptions(GenerationMethod.PlanDrivenExecution);
            var results = await ctx.GetAllTablesResult(options, new());

            // See Generated Queries
            var queries = results.Select(v => v.GeneratedQuery).ToList();

            // Create Code Generator
            var gen = new CodeContextGenerator(ctx, results.ToList());

            // Create Db Context Code
            string dbContextResult = gen.Generate();
        }
    }
}