namespace Task5Users.Helpers;

public static class IdHelper
{
    // IMPORTANT: returns a unique, unguessable value (used for e-mail confirmation tokens)
    // NOTE: Guid.NewGuid() is built on a cryptographic random generator in .NET
    public static string GetUniqIdValue() => Guid.NewGuid().ToString("N");
}
