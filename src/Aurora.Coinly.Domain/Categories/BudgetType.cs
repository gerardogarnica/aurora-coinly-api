namespace Aurora.Coinly.Domain.Categories;

// How the expense arrives: the same amount every month, a different one, or only now and then
public enum BudgetType
{
    Fixed,
    Variable,
    Occasional
}
