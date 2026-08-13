using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim;

namespace EchoSim;

public sealed class JobSetup
{
	public StatPreset Stats { get; set; } = new StatPreset();

	public bool StatsFromCharacterSheet { get; set; }

	public Dictionary<string, uint> GearSelection { get; set; } = new Dictionary<string, uint>();

	public Dictionary<string, List<int>> MateriaSelection { get; set; } = new Dictionary<string, List<int>>();

	public RelicAllocation Relic { get; set; } = new RelicAllocation();

	public Dictionary<string, int> InferredRelicStats { get; set; } = new Dictionary<string, int>();

	public StatPreset? BaselineStats { get; set; }

	public Dictionary<string, uint> BaselineGear { get; set; } = new Dictionary<string, uint>();

	public Dictionary<string, List<int>> BaselineMateria { get; set; } = new Dictionary<string, List<int>>();

	public Dictionary<string, int> BaselineRelicStats { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> ModelError { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> ModelCorrection { get; set; } = new Dictionary<string, int>();

	public uint FoodItemId { get; set; }

	public static JobSetup Capture(Configuration config)
	{
		return new JobSetup
		{
			Stats = config.Stats.Clone(),
			StatsFromCharacterSheet = config.StatsFromCharacterSheet,
			GearSelection = new Dictionary<string, uint>(config.GearSelection),
			MateriaSelection = CopyMelds(config.MateriaSelection),
			Relic = config.Relic.Clone(),
			InferredRelicStats = new Dictionary<string, int>(config.InferredRelicStats),
			BaselineStats = config.BaselineStats?.Clone(),
			BaselineGear = new Dictionary<string, uint>(config.BaselineGear),
			BaselineMateria = CopyMelds(config.BaselineMateria),
			BaselineRelicStats = new Dictionary<string, int>(config.BaselineRelicStats),
			ModelError = new Dictionary<string, int>(config.ModelError),
			ModelCorrection = new Dictionary<string, int>(config.ModelCorrection),
			FoodItemId = config.FoodItemId
		};
	}

	public void ApplyTo(Configuration config)
	{
		config.Stats = Stats.Clone();
		config.StatsFromCharacterSheet = StatsFromCharacterSheet;
		config.GearSelection = new Dictionary<string, uint>(GearSelection);
		config.MateriaSelection = CopyMelds(MateriaSelection);
		config.Relic = Relic.Clone();
		config.InferredRelicStats = new Dictionary<string, int>(InferredRelicStats);
		config.BaselineStats = BaselineStats?.Clone();
		config.BaselineGear = new Dictionary<string, uint>(BaselineGear);
		config.BaselineMateria = CopyMelds(BaselineMateria);
		config.BaselineRelicStats = new Dictionary<string, int>(BaselineRelicStats);
		config.ModelError = new Dictionary<string, int>(ModelError);
		config.ModelCorrection = new Dictionary<string, int>(ModelCorrection);
		config.FoodItemId = FoodItemId;
	}

	public static void Reset(Configuration config)
	{
		config.StatsFromCharacterSheet = false;
		config.GearSelection.Clear();
		config.MateriaSelection.Clear();
		config.Relic.Clear();
		config.InferredRelicStats.Clear();
		config.BaselineStats = null;
		config.BaselineGear.Clear();
		config.BaselineMateria.Clear();
		config.BaselineRelicStats.Clear();
		config.ModelError.Clear();
		config.ModelCorrection.Clear();
		config.FoodItemId = 0u;
	}

	private static Dictionary<string, List<int>> CopyMelds(IReadOnlyDictionary<string, List<int>> source)
	{
		return source.ToDictionary<KeyValuePair<string, List<int>>, string, List<int>>((KeyValuePair<string, List<int>> kv) => kv.Key, (KeyValuePair<string, List<int>> kv) => new List<int>(kv.Value));
	}
}
