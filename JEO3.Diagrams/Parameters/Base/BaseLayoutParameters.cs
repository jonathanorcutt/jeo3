namespace JEO3.Diagrams
{
    /// <summary>
    /// Base configuration parameters shared by or required dynamically by layout algorithms.
    /// </summary>
    public abstract class BaseLayoutParameters
    {
        // System wide sizing inputs from JSInterop canvas measurements
        public virtual double CanvasWidth { get; set; } = 1570;
        public virtual double CanvasHeight { get; set; } = 870;
        public virtual DiagramType DiagramType { get; set; }

        /// <summary>
        /// Creates a deep-copy preset clone for isolated tweaking.
        /// </summary>
        public abstract BaseLayoutParameters Clone();
    }
}
