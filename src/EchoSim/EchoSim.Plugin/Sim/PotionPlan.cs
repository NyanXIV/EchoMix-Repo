using System.Collections.Generic;

namespace EchoSim.Sim;

public sealed record PotionPlan(string Name, IReadOnlyList<double> Times)
{
	public static readonly PotionPlan Opener = new PotionPlan("Opener", [0.0]);

	public static readonly PotionPlan ZeroSix = new PotionPlan("0 / 6", [.. new double[2] { 0.0, 360.0 }]);

	public static readonly PotionPlan ZeroFiveTen = new PotionPlan("0 / 5 / 10", [.. new double[3] { 0.0, 300.0, 600.0 }]);

	public static readonly PotionPlan ZeroSixTenThirty = new PotionPlan("0 / 6 / 10:30", [.. new double[3] { 0.0, 360.0, 630.0 }]);

	public static readonly PotionPlan ZeroSixTwelve = new PotionPlan("0 / 6 / 12", [.. new double[3] { 0.0, 360.0, 720.0 }]);

	public static readonly PotionPlan[] All = new PotionPlan[5] { Opener, ZeroSix, ZeroFiveTen, ZeroSixTenThirty, ZeroSixTwelve };
}
