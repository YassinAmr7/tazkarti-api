namespace Tazkarti.API.Common;

// helpers shared by the list endpoints that filter by text and by date
public static class FilterHelpers
{
    // turns any date into UTC midnight of that day; npgsql only accepts UTC values for timestamptz columns
    public static DateTime ToUtcDate(DateTime value)
    {
        DateTime utcValue;

        if (value.Kind == DateTimeKind.Utc)
        {
            utcValue = value;
        }
        else if (value.Kind == DateTimeKind.Local)
        {
            utcValue = value.ToUniversalTime();
        }
        else
        {
            utcValue = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        return utcValue.Date;
    }

    // builds a "contains" pattern for ILIKE; % and _ typed by the user do not act as wildcards
    public static string ContainsPattern(string search)
    {
        string escaped = search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return "%" + escaped + "%";
    }
}
