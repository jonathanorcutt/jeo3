//using JEO3.Core;
//using JEO3.Engine;
//using JEO3.Extensions;
//using JEO3.Generation;
//using JEO3.Generation.Models;
//using JEO3.IO;
//using JEO3.IO.Directory;
//using JEO3.IO.File;
//using JEO3.Providers;
//using JEO3.Schema;

//namespace JEO3.Code;

///// <summary>Writes entities, queries and metadata CSVs to disk. Entity code itself comes from TableCodeGenerator.</summary>
//public sealed class ContextCodeGenerator
//{
//    #region State
//    private const string NewLine = CodeNaming.NewLine;
//    private readonly DatabaseContext _context;
//    private readonly CodeGenerationSettings _settings;
//    private readonly CodeOutputMapping _output;
//    #endregion

//    #region Initialization
//    // Takes the built context directly (the old constructors accepted an IDatabaseProvider but never used it, so _context was always null).
//    public ContextCodeGenerator(DatabaseContext context) : this(context, new CodeGenerationSettings()) { }
//    public ContextCodeGenerator(DatabaseContext context, CodeGenerationSettings settings)
//    {
//        _context = context;
//        _settings = settings;
//        _output = new CodeOutputMapping(_settings.OutputDataFilepath);
//    }
//    #endregion

//    #region Entry Point
//    public Task GenerateCode() => Task.Run(Generate);

//    private void Generate()
//    {
//        ArgumentNullException.ThrowIfNull(_context);
//        if (!_settings.OutputDataToFilesystem) return;

//        var aliases = CodeNaming.BuildTableAliases(_context.Tables);
//        CreateDirectories();
//        ExportMetadata();

//        foreach (var table in _context.Tables.OrderBy(t => t.SchemaName).ThenBy(t => t.Name))
//        {
//            var result = new DiagramDrivenGraphGenerator().Generate(table, QueryGenerationOptions.GetDefaultGenerationOptions());
//            WriteQuery(table, result);
//            WriteEntity(table, result, aliases);
//        }
//    }

//    private void WriteQuery(ITable table, QueryGenerationResult result)
//    {
//        var query = result.GeneratedQuery;
//        if (result.Tracker.Events.Any())
//        {
//            var events = result.Tracker.Events.Select(e => $"-- FromTableId: {e.FromTableId} ToTableId: {e.ToTableId} RelationId: {e.RelationId} Direction: {e.Direction} Depth: {e.Depth} Timestamp: {e.Timestamp} Message: {e.Reason}");
//            query += NewLine + "-- EVENTS:" + NewLine + string.Join(NewLine, events);
//        }
//        var folder = Path.Combine(_output.QueriesFolderPath, table.SchemaName);
//        EnsureDirectory(folder);
//        new FileObject(Path.Combine(folder, CodeNaming.SanitizeFileName(table.Name) + ".sql")).Create(query);
//    }

//    private void WriteEntity(ITable table, QueryGenerationResult result, IReadOnlyDictionary<(string Schema, string Name), string> aliases)
//    {
//        var code = new TableCodeGenerator(_context, table, _settings, aliases).GenerateTableCode(result);
//        var folder = Path.Combine(_output.EntitiesFolderPath, table.SchemaName);
//        EnsureDirectory(folder);
//        new FileObject(Path.Combine(folder, CodeNaming.SanitizeFileName(table.Name) + ".cs")).Create(code);
//    }
//    #endregion

//    #region Metadata
//    private void ExportMetadata()
//    {
//        WriteCsv(_output.IndexesFolderPath, "Indexes.csv", _context.Indexes.OrderBy(i => i.SchemaName).ThenBy(i => i.Name).ThenBy(i => i.IndexId));
//        WriteCsv(_output.MissingIndexesFolderPath, "MissingIndexes.csv", _context.MissingIndexes.OrderBy(i => i.SchemaName).ThenBy(i => i.TableName));
//        WriteCsv(_output.TriggersFolderPath, "Triggers.csv", _context.Triggers.OrderBy(t => t.Name));
//        WriteCsv(_output.ViewsFolderPath, "Views.csv", _context.Views.OrderBy(v => v.SchemaName).ThenBy(v => v.Name));
//        WriteCsv(_output.ProceduresFolderPath, "Procedures.csv", _context.Procedures.OrderBy(p => p.SchemaName).ThenBy(p => p.Name));
//        WriteCsv(_output.UDTFolderPath, "UserDefinedTypes.csv", _context.UserDefinedTypes.OrderBy(t => t.SchemaName).ThenBy(t => t.Name));
//    }

//    private static void WriteCsv<T>(string folderPath, string fileName, IEnumerable<T> values) => new FileObject(Path.Combine(folderPath, fileName)).Create(CsvUtility.ToCsv(values));
//    #endregion

//    #region Filesystem
//    private void CreateDirectories()
//    {
//        foreach (var path in GetTopLevelFolderPaths()) EnsureDirectory(path);
//        EnsureDirectory(_output.ProcedureDefinitionsFolderPath);
//        EnsureDirectory(_output.ViewDefinitionsFolderPath);

//        new FileObject(Path.Combine(_output.AttributesFolderPath, "JeoTable.cs")).Create(CodeAttributes.GetTableAttributeClass(_settings.Namespace));
//        new FileObject(Path.Combine(_output.AttributesFolderPath, "JeoKey.cs")).Create(CodeAttributes.GetKeyAttributeClass(_settings.Namespace));

//        foreach (var schema in _context.Tables.Select(t => t.SchemaName).Distinct(StringComparer.Ordinal)) EnsureDirectory(Path.Combine(_output.EntitiesFolderPath, schema));
//    }

//    private static void EnsureDirectory(string path)
//    {
//        var directory = new DirectoryObject(path);
//        if (!directory.Exists) directory.Create(System.Security.AccessControl.FileSystemRights.FullControl);
//    }

//    private List<string> GetTopLevelFolderPaths() =>
//    [
//        _output.AttributesFolderPath,
//        _output.EntitiesFolderPath,
//        _output.ProceduresFolderPath,
//        _output.IndexesFolderPath,
//        _output.QueriesFolderPath,
//        _output.ViewsFolderPath,
//        _output.MissingIndexesFolderPath,
//        _output.TriggersFolderPath,
//        _output.RelationsFolderPath,
//        _output.UDTFolderPath
//    ];
//    #endregion
//}
