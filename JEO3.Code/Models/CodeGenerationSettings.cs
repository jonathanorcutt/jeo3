namespace JEO3.Code
{
    public class CodeGenerationSettings
    {
        public string Namespace { get; set; } = "JEO3";
        public bool IncludeTableMetadata { get; set; } = false;
        public bool IncludeParentNavigationProperties { get; set; } = false;
        public bool IncludeParentNavigationPropertyAttribute { get; set; } = false;
        public bool IncludeTableKeyAttributes { get; set; } = false;
        public CodePlacementPosition ParentNavigationPropertyPosition { get; set; } = CodePlacementPosition.Top;
        public bool OutputDataToFilesystem { get; set; } = false;
        public string OutputDataFilepath { get; set; } = string.Empty;
    }
}
