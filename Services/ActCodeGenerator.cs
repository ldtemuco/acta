namespace ACTA.Services;

public static class ActCodeGenerator
{
    public static string Generate()
    {
        int year = DateTime.Now.Year;
        int number = Random.Shared.Next(0, 1000000);

        return $"{year:D4}{number:D6}";
    }

    public static string GenerateUnique(IEnumerable<string> existingCodes)
    {
        HashSet<string> codes = new(existingCodes);

        string code;

        do
        {
            code = Generate();
        }
        while (codes.Contains(code));

        return code;
    }
}