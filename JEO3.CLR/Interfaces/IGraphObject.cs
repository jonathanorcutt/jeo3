namespace JEO3.Clr
{
    public interface IGraphObject
    {
        // Ordinal Position e.g 1, 2, 3, 4, 5, 6, 7
        int? Ordinal { get; }

        // SNMP MIB OID Path e.g:

        // namespace JEO3.CLR                   ObjectId: None...
        // class Order                          ObjectId: 1
        //      public string OrderId           ObjectId: 1.1
        //      public DateTime DeliveryDate    ObjectId: 1.2
        //      public Address Address          ObjectId: 1.3
        //      public SalesPerson SalesPerson  ObjectId: 1.4
        //      public Customer Customer        ObjectId: 1.5

        // class Address                        ObjectId: 2
        // class SalesPerson                    ObjectId: 3
        // class Customer                       ObjectId: 4
        string? OID { get; }
        string Name { get; }
        string? Type { get; }
        Type? ClrType { get; }
        string? Namespace { get; }
        string? Assembly { get; }
        GraphObjectType ObjectType { get; }
    }
}
