using System.Collections.Generic;
using CombatAI.Comps;
using Verse;
using Verse.AI;

namespace CombatAI;

public static class JobLogUtility
{
	public static JobLog LogFor(this Pawn pawn, Job job, string tag = null)
	{
		ThingComp_CombatAI comp = pawn.AI();
		JobLog log = comp.jobLogs?.FirstOrDefault((JobLog j) => j.id == job.loadID) ?? null;
		if (log == null)
		{
			log = JobLog.For(pawn, job, tag);
			ThingComp_CombatAI thingComp_CombatAI = comp;
			if (thingComp_CombatAI.jobLogs == null)
			{
				thingComp_CombatAI.jobLogs = new List<JobLog>();
			}
			comp.jobLogs.Add(log);
		}
		return log;
	}
}
