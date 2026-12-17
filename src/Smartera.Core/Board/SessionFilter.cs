using System.Collections.Generic;
using System.Linq;

// The session chips: nothing selected shows everything, otherwise anything in one of the selected sessions.
public static class SessionFilter
{
    public static bool Shows(ICollection<int> selected, Ingredient ingredient) =>
        selected.Count == 0 || selected.Any(ingredient.SessionHasInstancesInIngredient);

    public static bool Shows(ICollection<int> selected, Instance instance) =>
        selected.Count == 0 || selected.Contains(instance.sessionNumber);
}
