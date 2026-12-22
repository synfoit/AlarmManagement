namespace AlarmManagementAPI.Helpers
{
    public static class AliasDictionary
    {
        public static Dictionary<string, string> Aliases
            = new()
        {
        {"EventID","SourceEventID"},
        {"PersonID","OperatorName"},
        {"ComputerID","ComputerName"}
        };
    }
}
