using System;
using System.Runtime.CompilerServices;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace EchoNav.Game;

public static class PhantomReader
{
	public unsafe static PhantomSnapshot Read()
	{
		try
		{
			PublicContentOccultCrescent* content = PublicContentOccultCrescent.GetInstance();
			if (content == null)
			{
				return PhantomSnapshot.Unavailable;
			}
			ref OccultCrescentState state = ref ((PublicContentOccultCrescent)content).State;
			Span<byte> levels = ((OccultCrescentState)(ref state)).SupportJobLevels;
			byte[] copy = new byte[levels.Length];
			for (int i = 0; i < levels.Length; i++)
			{
				copy[i] = levels[i];
			}
			return new PhantomSnapshot
			{
				Available = true,
				Levels = copy,
				CurrentJob = state.CurrentSupportJob,
				KnowledgePoints = state.CurrentKnowledge,
				KnowledgeNeeded = state.NeededKnowledge,
				KnowledgeLevel = state.KnowledgeLevelSync,
				UnknownBytes = ReadGaps(ref state)
			};
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not read phantom job state", Array.Empty<object>());
			return PhantomSnapshot.Unavailable;
		}
	}

	private unsafe static byte[] ReadGaps(ref OccultCrescentState state)
	{
		byte* raw = (byte*)Unsafe.AsPointer(in state);
		byte[] bytes = new byte[11];
		for (int i = 0; i < 6; i++)
		{
			bytes[i] = raw[112 + i];
		}
		for (int j = 0; j < 5; j++)
		{
			bytes[6 + j] = raw[147 + j];
		}
		return bytes;
	}

	public unsafe static bool ChangeJob(byte jobId)
	{
		try
		{
			AgentMKDSupportJobList* agent = AgentMKDSupportJobList.Instance();
			if (agent == null)
			{
				return false;
			}
			((AgentMKDSupportJobList)agent).ChangeSupportJob(jobId);
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, $"[EchoNav] Could not change phantom job to {jobId}", Array.Empty<object>());
			return false;
		}
	}
}
