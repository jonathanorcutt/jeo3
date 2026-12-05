using JEO3.Core;
using JEO3.Schema;

namespace JEO3.Contracts
{
    public interface IQueryTable
    {
        #region Properties
        Guid Id { get; }
        int TableObjectId { get; }
        int RelationshipObjectId { get; }
        ITable Table { get; }
        IQueryTable? Parent { get; }
        IRelation? Relationship { get; }
        TraversalDirection Direction { get; }
        bool RequiresLeftJoin { get; }
        string Alias { get; }
        int Depth { get; }
        List<IQueryTable> GetNodesToRoot(List<IQueryTable>? results = null);
        HashSet<ITable> GetAllTables(HashSet<ITable>? results = null);
        //bool IsLogicalHub(IQueryTable node, List<IQueryTable> allNodes, int branchThreshold = 3);
        #endregion
    }
}
