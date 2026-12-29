namespace Aurora.Coinly.Application.Categories.LoadCatalog;

// Starter catalog offered to a person with no categories. Content, not a business rule:
// changing it never touches categories that were already loaded.
internal static class StarterCategoryCatalog
{
    internal static IReadOnlyCollection<CatalogCategory> Categories { get; } =
    [
        new(
            "Vivienda",
            TransactionType.Expense,
            "house",
            "#6366F1",
            [
                new("Arriendo", BudgetType.Fixed),
                new("Hipoteca", BudgetType.Fixed),
                new("Alícuota", BudgetType.Fixed),
                new("Mantenimiento y reparaciones", BudgetType.Occasional),
                new("Jardín y limpieza", BudgetType.Variable),
                new("Seguro de vivienda", BudgetType.Fixed),
                new("Impuestos y tasas", BudgetType.Occasional),
            ]),
        new(
            "Servicios básicos",
            TransactionType.Expense,
            "plug",
            "#F59E0B",
            [
                new("Luz", BudgetType.Variable),
                new("Agua", BudgetType.Variable),
                new("Gas", BudgetType.Variable),
                new("Internet", BudgetType.Fixed),
                new("Telefonía", BudgetType.Fixed),
            ]),
        new(
            "Víveres",
            TransactionType.Expense,
            "shopping-cart",
            "#22C55E",
            [
                new("Supermercado", BudgetType.Variable),
                new("Tiendas", BudgetType.Variable),
                new("Panadería y pastelería", BudgetType.Variable),
                new("Otros alimentos", BudgetType.Variable),
            ]),
        new(
            "Restaurantes y delivery",
            TransactionType.Expense,
            "utensils",
            "#F97316",
            [
                new("Restaurantes y cafés", BudgetType.Variable),
                new("Comida rápida", BudgetType.Variable),
                new("Delivery", BudgetType.Variable),
            ]),
        new(
            "Transporte y vehículos",
            TransactionType.Expense,
            "car",
            "#3B82F6",
            [
                new("Combustible", BudgetType.Variable),
                new("Mantenimiento y reparaciones", BudgetType.Occasional),
                new("Parqueo y peajes", BudgetType.Variable),
                new("Tasas", BudgetType.Occasional),
                new("Seguro de vehículo", BudgetType.Fixed),
                new("Taxis y apps", BudgetType.Variable),
                new("Transporte público", BudgetType.Variable),
                new("Multas", BudgetType.Occasional),
            ]),
        new(
            "Salud",
            TransactionType.Expense,
            "heart-pulse",
            "#EF4444",
            [
                new("Seguro médico", BudgetType.Fixed),
                new("Consultas y exámenes", BudgetType.Variable),
                new("Medicinas", BudgetType.Variable),
                new("Suplementos", BudgetType.Variable),
                new("Gimnasio", BudgetType.Fixed),
            ]),
        new(
            "Educación",
            TransactionType.Expense,
            "graduation-cap",
            "#0EA5E9",
            [
                new("Colegiaturas y matrículas", BudgetType.Occasional),
                new("Cursos y libros", BudgetType.Occasional),
                new("Útiles escolares", BudgetType.Occasional),
            ]),
        new(
            "Compras y hogar",
            TransactionType.Expense,
            "shopping-bag",
            "#EC4899",
            [
                new("Ropa y calzado", BudgetType.Occasional),
                new("Accesorios", BudgetType.Occasional),
                new("Joyería", BudgetType.Occasional),
                new("Cuidado personal", BudgetType.Variable),
                new("Artículos para el hogar", BudgetType.Occasional),
                new("Herramientas", BudgetType.Occasional),
                new("Mascotas", BudgetType.Variable),
                new("Papelería", BudgetType.Occasional),
            ]),
        new(
            "Ocio y viajes",
            TransactionType.Expense,
            "plane",
            "#14B8A6",
            [
                new("Viajes", BudgetType.Occasional),
                new("Cine y teatro", BudgetType.Variable),
                new("Deportes", BudgetType.Variable),
                new("Paseos", BudgetType.Occasional),
            ]),
        new(
            "Suscripciones y tecnología",
            TransactionType.Expense,
            "smartphone",
            "#8B5CF6",
            [
                new("Streaming", BudgetType.Fixed),
                new("Software", BudgetType.Fixed),
                new("Electrónicos", BudgetType.Occasional),
            ]),
        new(
            "Finanzas e impuestos",
            TransactionType.Expense,
            "landmark",
            "#64748B",
            [
                new("Comisiones bancarias", BudgetType.Variable),
                new("Intereses", BudgetType.Variable),
                new("Préstamos", BudgetType.Fixed),
                new("Impuestos", BudgetType.Occasional),
                new("Seguridad social", BudgetType.Fixed),
                new("Seguro de vida", BudgetType.Fixed),
                new("Seguros de tarjetas", BudgetType.Fixed),
                new("Bienes raíces", BudgetType.Occasional),
                new("Trámites", BudgetType.Occasional),
            ]),
        new(
            "Trabajo y negocio",
            TransactionType.Expense,
            "briefcase",
            "#A16207",
            [
                new("Herramientas y software", BudgetType.Fixed),
                new("Equipos de trabajo", BudgetType.Occasional),
                new("Servicios profesionales", BudgetType.Fixed),
                new("Comisiones", BudgetType.Variable),
            ]),
        new(
            "Otros",
            TransactionType.Expense,
            "ellipsis",
            "#78716C",
            [
                new("Regalos", BudgetType.Occasional),
                new("Celebraciones", BudgetType.Occasional),
                new("Donaciones", BudgetType.Variable),
                new("Colaboraciones", BudgetType.Variable),
                new("Loterías y apuestas", BudgetType.Variable),
                new("Gastos menores", BudgetType.Variable),
            ]),
        new(
            "Trabajo",
            TransactionType.Income,
            "wallet",
            "#16A34A",
            [
                new("Sueldo"),
                new("Bonos y comisiones"),
                new("Trabajo independiente"),
            ]),
        new(
            "Inversiones",
            TransactionType.Income,
            "trending-up",
            "#0D9488",
            [
                new("Intereses"),
                new("Dividendos y rendimientos"),
                new("Arriendos cobrados"),
            ]),
        new(
            "Otros ingresos",
            TransactionType.Income,
            "circle-plus",
            "#84CC16",
            [
                new("Regalos recibidos"),
                new("Reembolsos"),
                new("Ventas"),
                new("Varios"),
            ]),
    ];

    internal sealed record CatalogCategory(
        string Name,
        TransactionType Type,
        string Icon,
        string Color,
        IReadOnlyCollection<CatalogSubcategory> Subcategories);

    // Income subcategories have no budget type
    internal sealed record CatalogSubcategory(
        string Name,
        BudgetType? BudgetType = null);
}
