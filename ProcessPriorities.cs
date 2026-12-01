using System.Diagnostics;

namespace GestionnaireDesTaches98;

internal static class ProcessPriorities
{
    public static readonly ProcessPriorityClass[] Ordered =
    [
        ProcessPriorityClass.RealTime,
        ProcessPriorityClass.High,
        ProcessPriorityClass.AboveNormal,
        ProcessPriorityClass.Normal,
        ProcessPriorityClass.BelowNormal,
        ProcessPriorityClass.Idle,
    ];

    public static string Describe(ProcessPriorityClass priority)
    {
        return priority switch
        {
            ProcessPriorityClass.RealTime => "Temps réel",
            ProcessPriorityClass.High => "Haute",
            ProcessPriorityClass.AboveNormal => "Supérieure à la normale",
            ProcessPriorityClass.Normal => "Normale",
            ProcessPriorityClass.BelowNormal => "Inférieure à la normale",
            ProcessPriorityClass.Idle => "Basse",
            _ => priority.ToString(),
        };
    }

    public static int Rank(ProcessPriorityClass priority)
    {
        return Ordered.Length - Array.IndexOf(Ordered, priority);
    }

    public static ProcessPriorityClass? FromBasePriority(int basePriority)
    {
        return basePriority switch
        {
            >= 24 => ProcessPriorityClass.RealTime,
            >= 13 => ProcessPriorityClass.High,
            >= 10 => ProcessPriorityClass.AboveNormal,
            >= 8 => ProcessPriorityClass.Normal,
            >= 6 => ProcessPriorityClass.BelowNormal,
            >= 1 => ProcessPriorityClass.Idle,
            _ => null,
        };
    }
}
