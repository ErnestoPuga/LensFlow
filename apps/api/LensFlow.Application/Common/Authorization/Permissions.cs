namespace LensFlow.Application.Common.Authorization;

public static class Permissions
{
    public static class Users
    {
        public const string View = "Users.View";
        public const string Manage = "Users.Manage";
    }

    public static class Roles
    {
        public const string View = "Roles.View";
        public const string Manage = "Roles.Manage";
    }

    public static class Branches
    {
        public const string View = "Branches.View";
        public const string Manage = "Branches.Manage";
    }

    public static class Warehouses
    {
        public const string View = "Warehouses.View";
        public const string Manage = "Warehouses.Manage";
    }

    public static class Settings
    {
        public const string View = "Settings.View";
        public const string Manage = "Settings.Manage";
    }

    public static class Audit
    {
        public const string View = "Audit.View";
    }

    public static class Customers
    {
        public const string View = "Customers.View";
        public const string Manage = "Customers.Manage";
    }

    public static class Patients
    {
        public const string View = "Patients.View";
        public const string Manage = "Patients.Manage";
    }

    public static class CommercialConditions
    {
    public const string View =
        "CommercialConditions.View";

    public const string Manage =
        "CommercialConditions.Manage";
    }

    public static class Quotations
{
    public const string View = "Quotations.View";
    public const string Manage = "Quotations.Manage";
}

    public static class Orders
    {
        public const string View = "Orders.View";
        public const string Manage = "Orders.Manage";
    }

    public static class SalesHistory
    {
        public const string View = "SalesHistory.View";
    }

    public static IReadOnlyCollection<string> All { get; } =
        new[]
        {
            Users.View,
            Users.Manage,

            Roles.View,
            Roles.Manage,

            Branches.View,
            Branches.Manage,

            Warehouses.View,
            Warehouses.Manage,

            Settings.View,
            Settings.Manage,
            Audit.View,

            Customers.View,
            Customers.Manage,

            Patients.View,
            Patients.Manage,

            CommercialConditions.View,
            CommercialConditions.Manage,

            Quotations.View,
            Quotations.Manage,

            Orders.View,
            Orders.Manage,

            SalesHistory.View,

            SalesCatalog.View,
            SalesCatalog.Manage,
        };


        public static class SalesCatalog
{
    public const string View =
        "SalesCatalog.View";

    public const string Manage =
        "SalesCatalog.Manage";
}
}
