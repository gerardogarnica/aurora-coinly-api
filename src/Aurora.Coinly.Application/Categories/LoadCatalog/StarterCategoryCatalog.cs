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
            ["Arriendo", "Hipoteca", "Alícuota", "Mantenimiento y reparaciones", "Jardín y limpieza", "Seguro de vivienda", "Impuestos y tasas"]),
        new(
            "Servicios básicos",
            TransactionType.Expense,
            "plug",
            "#F59E0B",
            ["Luz", "Agua", "Gas", "Internet", "Telefonía"]),
        new(
            "Víveres",
            TransactionType.Expense,
            "shopping-cart",
            "#22C55E",
            ["Supermercado", "Tiendas", "Panadería y pastelería", "Otros alimentos"]),
        new(
            "Restaurantes y delivery",
            TransactionType.Expense,
            "utensils",
            "#F97316",
            ["Restaurantes y cafés", "Comida rápida", "Delivery"]),
        new(
            "Transporte y vehículos",
            TransactionType.Expense,
            "car",
            "#3B82F6",
            ["Combustible", "Mantenimiento y reparaciones", "Parqueo y peajes", "Tasas", "Seguro de vehículo", "Taxis y apps", "Transporte público", "Multas"]),
        new(
            "Salud",
            TransactionType.Expense,
            "heart-pulse",
            "#EF4444",
            ["Seguro médico", "Consultas y exámenes", "Medicinas", "Suplementos", "Gimnasio"]),
        new(
            "Educación",
            TransactionType.Expense,
            "graduation-cap",
            "#0EA5E9",
            ["Colegiaturas y matrículas", "Cursos y libros", "Útiles escolares"]),
        new(
            "Compras y hogar",
            TransactionType.Expense,
            "shopping-bag",
            "#EC4899",
            ["Ropa y calzado", "Accesorios", "Joyería", "Cuidado personal", "Artículos para el hogar", "Herramientas", "Mascotas", "Papelería"]),
        new(
            "Ocio y viajes",
            TransactionType.Expense,
            "plane",
            "#14B8A6",
            ["Viajes", "Cine y teatro", "Deportes", "Paseos"]),
        new(
            "Suscripciones y tecnología",
            TransactionType.Expense,
            "smartphone",
            "#8B5CF6",
            ["Streaming", "Software", "Electrónicos"]),
        new(
            "Finanzas e impuestos",
            TransactionType.Expense,
            "landmark",
            "#64748B",
            ["Comisiones bancarias", "Intereses", "Préstamos", "Impuestos", "Seguridad social", "Seguro de vida", "Seguros de tarjetas", "Trámites"]),
        new(
            "Trabajo y negocio",
            TransactionType.Expense,
            "briefcase",
            "#A16207",
            ["Herramientas y software", "Equipos de trabajo", "Servicios profesionales", "Comisiones"]),
        new(
            "Ahorro e inversión",
            TransactionType.Expense,
            "piggy-bank",
            "#10B981",
            ["Ahorro", "Fondo de emergencia", "Inversiones", "Bienes raíces"]),
        new(
            "Otros",
            TransactionType.Expense,
            "ellipsis",
            "#78716C",
            ["Regalos", "Celebraciones", "Donaciones", "Colaboraciones", "Loterías y apuestas", "Gastos menores"]),
        new(
            "Trabajo",
            TransactionType.Income,
            "wallet",
            "#16A34A",
            ["Sueldo", "Bonos y comisiones", "Trabajo independiente"]),
        new(
            "Inversiones",
            TransactionType.Income,
            "trending-up",
            "#0D9488",
            ["Intereses", "Dividendos y rendimientos", "Arriendos cobrados"]),
        new(
            "Otros ingresos",
            TransactionType.Income,
            "circle-plus",
            "#84CC16",
            ["Regalos recibidos", "Reembolsos", "Ventas", "Varios"]),
    ];

    internal sealed record CatalogCategory(
        string Name,
        TransactionType Type,
        string Icon,
        string Color,
        IReadOnlyCollection<string> Subcategories);
}
