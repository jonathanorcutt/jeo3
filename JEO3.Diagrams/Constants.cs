namespace JEO3.Diagrams
{
    internal static class Constants
    {
        private static int DefaultNodeWidth = 110;
        private static int DefaultNodeHeight = 26;
        private static int DefaultERNodeWidth = 100;
        private static int DefaultERNodeHeight = 100;

        internal static int GetDefaultWidth(DiagramType diagramType) => diagramType == DiagramType.Er ? DefaultERNodeWidth : DefaultNodeWidth;
        internal static int GetDefaultHeight(DiagramType diagramType) => diagramType == DiagramType.Er ? DefaultERNodeHeight : DefaultNodeHeight;
    }
}
