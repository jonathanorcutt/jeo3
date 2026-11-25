using System.Text.Json.Serialization;

namespace JEO3.Engine.Models
{
    public sealed class FlatRelation
    {
        #region Properties

        [JsonInclude]
        public int ObjectId { get; private set; }

        [JsonInclude]
        public string KeyName { get; private set; }

        [JsonInclude]
        public string KeyType { get; private set; }

        [JsonInclude]
        public DateTime CreatedDate { get; private set; }
        [JsonInclude]
        public DateTime ModifiedDate { get; private set; }

        [JsonInclude]
        public string DeleteAction { get; private set; }
        [JsonInclude]
        public string UpdateAction { get; private set; }

        // Table Keys
        [JsonInclude]
        public string PrimaryTablePath { get; private set; }
        [JsonInclude]
        public string ForeignTablePath { get; private set; }

        // Column Keys
        [JsonInclude]
        public string PrimaryColumnPath { get; private set; }
        [JsonInclude]
        public string ForeignColumnPath { get; private set; }

        // Schema Name
        [JsonInclude]
        public string PrimarySchema { get; private set; }
        [JsonInclude]
        public string ForeignSchema { get; private set; }

        // Table Name
        [JsonInclude]
        public string PrimaryTableName { get; private set; }
        [JsonInclude]
        public string ForeignTableName { get; private set; }

        // Column Name
        [JsonInclude]
        public string PrimaryColumnName { get; private set; }
        [JsonInclude]
        public string ForeignColumnName { get; private set; }

        // DataType -> Delete Later
        [JsonInclude]
        public string PrimaryDataType { get; private set; }
        [JsonInclude]
        public string ForeignDataType { get; private set; }

        // Aux Data
        [JsonInclude]
        public bool IsComposite { get; private set; }
        [JsonInclude]
        public bool IsNullable { get; private set; }
        [JsonInclude]
        public bool IsDisabled { get; private set; }
        [JsonInclude]
        public bool IsComputed { get; private set; }

        public string Key => $"{PrimarySchema}.{PrimaryTableName}.{PrimaryColumnName}._{ForeignSchema}.{ForeignTableName}.{ForeignColumnName}";

        #endregion
    }
}
