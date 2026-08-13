using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.Config;
using Dalamud.Plugin.Services;

namespace EchoNav.Nav;

public sealed class MovementDriver
{
	private enum Phase
	{
		Idle,
		ProbeForward,
		ProbeLateral,
		Steering,
		Recovering
	}

	private readonly record struct MoveCombo(string Label, float Offset, ushort[] Keys);

	private const long RecoveryMs = 1200L;

	private const int MaxRecoveries = 3;

	private static readonly MoveCombo[] Combos = new MoveCombo[8]
	{
		new MoveCombo("W", 0f, new ushort[1] { 17 }),
		new MoveCombo("WD", (float)Math.PI / 4f, new ushort[2] { 17, 32 }),
		new MoveCombo("D", (float)Math.PI / 2f, new ushort[1] { 32 }),
		new MoveCombo("SD", (float)Math.PI * 3f / 4f, new ushort[2] { 31, 32 }),
		new MoveCombo("S", (float)Math.PI, new ushort[1] { 31 }),
		new MoveCombo("SA", (float)Math.PI * -3f / 4f, new ushort[2] { 31, 30 }),
		new MoveCombo("A", -(float)Math.PI / 2f, new ushort[1] { 30 }),
		new MoveCombo("WA", -(float)Math.PI / 4f, new ushort[2] { 17, 30 })
	};

	private const float ComboSwitchMargin = 0.2f;

	private const long MinComboHoldMs = 250L;

	private const long ProbeForwardMs = 500L;

	private const long ProbeLateralMs = 400L;

	private const float ProbeMinDistance = 0.5f;

	private const int MaxProbeAttempts = 4;

	private const float HeadingSampleDistance = 2.5f;

	private const float HeadingBlend = 0.2f;

	private const float StuckDistance = 0.7f;

	private const long StuckWindowMs = 3000L;

	private readonly IGameConfig gameConfig;

	private readonly Configuration configuration;

	private readonly MovementOverride movementOverride;

	private readonly MountController mountController;

	private bool running;

	private Phase phase;

	private float arriveWithin;

	private IReadOnlyList<Vector3> route = Array.Empty<Vector3>();

	private int routeIndex;

	private const float WaypointTolerance = 1f;

	private MoveCombo? heldCombo;

	private long comboEngagedTick;

	private long phaseStartTick;

	private int probeAttempts;

	private Vector3 probeStartPosition;

	private float probeForwardBearing;

	private float cameraHeading;

	private Vector3 headingSampleAnchor;

	private Vector3 stuckAnchor;

	private long stuckAnchorTick;

	private Func<Vector3, IReadOnlyList<Vector3>>? replan;

	private Vector3 finalDestination;

	private long runStartedTick;

	private int recoveryAttempts;

	private long recoveryUntilTick;

	private bool recoverLeft;

	private const float MountWorthwhileDistance = 60f;

	private const float ThreatRadius = 18f;

	private const float MaxDeflection = (float)Math.PI * 7f / 18f;

	private const float DeflectionProbe = 5f;

	private const float DeflectionClearance = 2f;

	private const float PushStrength = 3f;

	private float offsetSameSense;

	private float offsetOppositeSense;

	private float errorSameSense = float.MaxValue;

	private float errorOppositeSense = float.MaxValue;

	private int cameraSamples;

	private const int CameraSamplesNeeded = 3;

	private Vector3 destination
	{
		get
		{
			if (routeIndex >= route.Count)
			{
				return Vector3.Zero;
			}
			return route[routeIndex];
		}
	}

	public long LastCancelledTick { get; private set; }

	public MovementStatus Status { get; private set; }

	public string StatusDetail { get; private set; } = string.Empty;

	public bool IsRunning => running;

	public Vector3 Destination => destination;

	public Vector3 FinalDestination => finalDestination;

	public string TargetLabel { get; private set; } = string.Empty;

	public float LastDistance { get; private set; }

	public float CameraHeading => cameraHeading;

	public bool UsingLiveCamera { get; private set; }

	public float LastRelativeBearing { get; private set; }

	public string RouteProgress
	{
		get
		{
			if (route.Count != 0)
			{
				return $"{routeIndex + 1}/{route.Count}";
			}
			return "-";
		}
	}

	public bool UsingHook => movementOverride.Available;

	public string HookUnavailableReason => movementOverride.UnavailableReason;

	public string CurrentCombo
	{
		get
		{
			object obj;
			if (!UsingHook)
			{
				obj = heldCombo?.Label;
				if (obj == null)
				{
					return "-";
				}
			}
			else
			{
				obj = $"{movementOverride.Direction.X:F2},{movementOverride.Direction.Y:F2}";
			}
			return (string)obj;
		}
	}

	public bool? LateralProbePositive => configuration.LateralProbePositive;

	public bool IsCalibrated => configuration.LateralProbePositive.HasValue;

	public uint? ObservedMoveMode { get; private set; }

	public bool SuppressMount { get; set; }

	public IReadOnlyList<Vector3> Threats { get; set; } = Array.Empty<Vector3>();

	public Func<Vector3, bool>? IsOpenGround { get; set; }

	public int ThreatsPushing { get; private set; }

	public float DeflectionDegrees { get; private set; }

	public bool DeflectionBlocked { get; private set; }

	private float? AlignedCameraHeading
	{
		get
		{
			if (cameraSamples >= 3)
			{
				float? heading = CameraReader.Heading;
				if (heading.HasValue)
				{
					float raw = heading.GetValueOrDefault();
					return (errorSameSense <= errorOppositeSense) ? NormalizeAngle(raw + offsetSameSense) : NormalizeAngle(0f - raw + offsetOppositeSense);
				}
			}
			return null;
		}
	}

	public MovementDriver(IGameConfig gameConfig, Configuration configuration, MovementOverride movementOverride, MountController mountController)
	{
		this.gameConfig = gameConfig;
		this.configuration = configuration;
		this.movementOverride = movementOverride;
		this.mountController = mountController;
	}

	public void Start(IReadOnlyList<Vector3> plannedRoute, float arriveWithinYalms, string label = "", Func<Vector3, IReadOnlyList<Vector3>>? replanner = null)
	{
		Stop();
		if (plannedRoute.Count != 0)
		{
			TargetLabel = label;
			route = plannedRoute;
			routeIndex = 0;
			replan = replanner;
			finalDestination = plannedRoute[plannedRoute.Count - 1];
			recoveryAttempts = 0;
			arriveWithin = MathF.Max(arriveWithinYalms, 2f);
			running = true;
			StatusDetail = string.Empty;
			phaseStartTick = 0L;
			probeAttempts = 0;
			stuckAnchorTick = 0L;
			runStartedTick = Environment.TickCount64;
			ReadMoveMode();
			mountController.Reset();
			if (configuration.HasFullCalibration && CameraReader.Heading.HasValue)
			{
				RestoreCameraAlignment();
				BeginSteering();
			}
			else
			{
				BeginProbing();
			}
		}
	}

	public void Dismount()
	{
		mountController.TryDismount();
	}

	public void Stop()
	{
		ReleaseAll();
		if (running)
		{
			Status = MovementStatus.Idle;
		}
		running = false;
		phase = Phase.Idle;
		StatusDetail = string.Empty;
	}

	public void Tick(Vector3 playerPosition)
	{
		if (!running)
		{
			return;
		}
		if (movementOverride.LastPlayerInputTick > runStartedTick)
		{
			ReleaseAll();
			running = false;
			phase = Phase.Idle;
			Status = MovementStatus.Cancelled;
			StatusDetail = "Cancelled - you took the controls.";
			LastCancelledTick = Environment.TickCount64;
			return;
		}
		if (!UsingHook && !KeyboardInput.IsGameFocused)
		{
			ReleaseAll();
			Status = MovementStatus.WaitingForFocus;
			StatusDetail = "Click back into the game to resume.";
			return;
		}
		KeepMounted(playerPosition);
		switch (phase)
		{
		case Phase.ProbeForward:
			TickProbe(playerPosition, 0f, 500L, OnForwardProbed);
			break;
		case Phase.ProbeLateral:
			TickProbe(playerPosition, (float)Math.PI / 2f, 400L, OnLateralProbed);
			break;
		case Phase.Steering:
			TickSteering(playerPosition);
			break;
		case Phase.Recovering:
			TickRecovering(playerPosition);
			break;
		}
	}

	private void BeginProbing()
	{
		phase = Phase.ProbeForward;
		Status = MovementStatus.Probing;
		StatusDetail = "Getting my bearings...";
		phaseStartTick = 0L;
		probeAttempts = 0;
	}

	private float RemainingDistance(Vector3 playerPosition)
	{
		if (routeIndex >= route.Count)
		{
			return 0f;
		}
		float total = Vector3.Distance(playerPosition, route[routeIndex]);
		for (int i = routeIndex; i < route.Count - 1; i++)
		{
			total += Vector3.Distance(route[i], route[i + 1]);
		}
		return total;
	}

	private void KeepMounted(Vector3 playerPosition)
	{
		if (!SuppressMount && configuration.AutoMount && mountController.CanTryMount && !(RemainingDistance(playerPosition) < 60f))
		{
			mountController.TryMount();
		}
	}

	private void TickProbe(Vector3 playerPosition, float relative, long durationMs, Action<float> onMeasured)
	{
		long now = Environment.TickCount64;
		if (phaseStartTick == 0L)
		{
			probeStartPosition = playerPosition;
			phaseStartTick = now;
			ApplyRawDirection(relative);
		}
		else
		{
			if (now - phaseStartTick < durationMs)
			{
				return;
			}
			ReleaseAll();
			Vector3 travelled = playerPosition - probeStartPosition;
			Vector2 flat = new Vector2(travelled.X, travelled.Z);
			if (flat.Length() < 0.5f)
			{
				if (++probeAttempts >= 4)
				{
					Fail("Couldn't get moving - try again somewhere with room to walk.");
				}
				else
				{
					phaseStartTick = 0L;
				}
			}
			else
			{
				onMeasured(MathF.Atan2(flat.X, flat.Y));
			}
		}
	}

	private void OnForwardProbed(float bearing)
	{
		probeForwardBearing = bearing;
		cameraHeading = bearing;
		phaseStartTick = 0L;
		probeAttempts = 0;
		if (IsCalibrated)
		{
			BeginSteering();
			return;
		}
		phase = Phase.ProbeLateral;
		StatusDetail = "Checking which way is which...";
	}

	private void OnLateralProbed(float bearing)
	{
		configuration.LateralProbePositive = NormalizeAngle(bearing - probeForwardBearing) > 0f;
		configuration.Save();
		phaseStartTick = 0L;
		probeAttempts = 0;
		BeginSteering();
	}

	private void BeginSteering()
	{
		phase = Phase.Steering;
		Status = MovementStatus.Running;
		StatusDetail = string.Empty;
		stuckAnchorTick = 0L;
		headingSampleAnchor = Vector3.Zero;
	}

	private void TickSteering(Vector3 playerPosition)
	{
		Vector3 toTarget = destination - playerPosition;
		float flatDistance = (LastDistance = new Vector2(toTarget.X, toTarget.Z).Length());
		bool onFinalLeg = routeIndex >= route.Count - 1;
		if (flatDistance <= (onFinalLeg ? arriveWithin : 1f) || (!onFinalLeg && HasPassed(playerPosition, toTarget)))
		{
			if (!onFinalLeg)
			{
				routeIndex++;
				stuckAnchorTick = 0L;
				return;
			}
			ReleaseAll();
			running = false;
			phase = Phase.Idle;
			Status = MovementStatus.Arrived;
			StatusDetail = $"Arrived (within {arriveWithin:F0}y).";
		}
		else
		{
			RefineCameraHeading(playerPosition);
			UpdateStuckDetection(playerPosition);
			if (Status != MovementStatus.Blocked)
			{
				float heading = AlignedCameraHeading ?? cameraHeading;
				UsingLiveCamera = AlignedCameraHeading.HasValue;
				Vector2 course = Deflect(playerPosition, new Vector2(toTarget.X, toTarget.Z));
				float relative = (LastRelativeBearing = NormalizeAngle(MathF.Atan2(course.X, course.Y) - heading));
				ApplyRawDirection(ToRawAxis(relative));
				Status = MovementStatus.Running;
			}
		}
	}

	private Vector2 Deflect(Vector3 playerPosition, Vector2 toTarget)
	{
		ThreatsPushing = 0;
		DeflectionDegrees = 0f;
		DeflectionBlocked = false;
		if (!configuration.AvoidMonsters || Threats.Count == 0 || toTarget.LengthSquared() < 0.01f)
		{
			return toTarget;
		}
		Vector2 course = Vector2.Normalize(toTarget);
		Vector2 push = Vector2.Zero;
		foreach (Vector3 threat in Threats)
		{
			Vector2 away = new Vector2(playerPosition.X - threat.X, playerPosition.Z - threat.Z);
			float distance = away.Length();
			if (!(distance >= 18f) && !(distance < 0.01f))
			{
				Vector2 toThreat = -away / distance;
				if (!(Vector2.Dot(course, toThreat) <= 0f))
				{
					ThreatsPushing++;
					float closeness = MathF.Sqrt(1f - distance / 18f);
					push += away / distance * closeness * 3f;
				}
			}
		}
		if (push.LengthSquared() < 0.0001f)
		{
			return toTarget;
		}
		Vector2 bent = Vector2.Normalize(course + push);
		float turn = MathF.Atan2(bent.X, bent.Y) - MathF.Atan2(course.X, course.Y);
		turn = NormalizeAngle(turn);
		if (MathF.Abs(turn) > (float)Math.PI * 7f / 18f)
		{
			turn = (float)MathF.Sign(turn) * ((float)Math.PI * 7f / 18f);
		}
		float original = MathF.Atan2(course.X, course.Y);
		Vector2 steered = new Vector2(MathF.Sin(original + turn), MathF.Cos(original + turn));
		Vector3 ahead = playerPosition + new Vector3(steered.X, 0f, steered.Y) * 5f;
		Func<Vector3, bool>? isOpenGround = IsOpenGround;
		if (isOpenGround == null || !isOpenGround(ahead))
		{
			DeflectionBlocked = true;
			return toTarget;
		}
		DeflectionDegrees = turn * 180f / (float)Math.PI;
		return steered * toTarget.Length();
	}

	private bool HasPassed(Vector3 playerPosition, Vector3 toTarget)
	{
		if (routeIndex <= 0 || routeIndex >= route.Count)
		{
			return false;
		}
		Vector3 from = route[routeIndex - 1];
		Vector3 corner = route[routeIndex];
		Vector2 leg = new Vector2(corner.X - from.X, corner.Z - from.Z);
		if (leg.LengthSquared() < 0.01f)
		{
			return false;
		}
		leg = Vector2.Normalize(leg);
		return Vector2.Dot(new Vector2(toTarget.X, toTarget.Z), leg) < -0.5f;
	}

	private float ToRawAxis(float relative)
	{
		if (!(configuration.LateralProbePositive ?? true))
		{
			return 0f - relative;
		}
		return relative;
	}

	private void ApplyRawDirection(float rawRelative)
	{
		if (UsingHook)
		{
			movementOverride.Direction = new Vector2(MathF.Sin(rawRelative), MathF.Cos(rawRelative));
			movementOverride.Enabled = true;
		}
		else
		{
			SelectCombo(rawRelative);
		}
	}

	private void SelectCombo(float rawRelative)
	{
		long now = Environment.TickCount64;
		MoveCombo best = Combos[0];
		float bestError = (float)Math.PI * 2f;
		MoveCombo[] combos = Combos;
		for (int i = 0; i < combos.Length; i++)
		{
			MoveCombo combo = combos[i];
			float error = MathF.Abs(NormalizeAngle(rawRelative - combo.Offset));
			if (error < bestError)
			{
				bestError = error;
				best = combo;
			}
		}
		MoveCombo? moveCombo = heldCombo;
		if (moveCombo.HasValue)
		{
			MoveCombo current = moveCombo.GetValueOrDefault();
			if (current.Label == best.Label)
			{
				return;
			}
			float currentError = MathF.Abs(NormalizeAngle(rawRelative - current.Offset));
			if (now - comboEngagedTick < 250 || currentError - bestError < 0.2f)
			{
				return;
			}
		}
		HoldCombo(best);
	}

	private void RefineCameraHeading(Vector3 playerPosition)
	{
		float? appliedRaw = ((!UsingHook) ? heldCombo?.Offset : (movementOverride.Enabled ? new float?(MathF.Atan2(movementOverride.Direction.X, movementOverride.Direction.Y)) : ((float?)null)));
		if (appliedRaw.HasValue)
		{
			float raw = appliedRaw.GetValueOrDefault();
			if (headingSampleAnchor == Vector3.Zero)
			{
				headingSampleAnchor = playerPosition;
				return;
			}
			Vector3 travelled = playerPosition - headingSampleAnchor;
			Vector2 flat = new Vector2(travelled.X, travelled.Z);
			if (!(flat.Length() < 2.5f))
			{
				headingSampleAnchor = playerPosition;
				float implied = NormalizeAngle(MathF.Atan2(flat.X, flat.Y) - ToRawAxis(raw));
				cameraHeading = NormalizeAngle(cameraHeading + NormalizeAngle(implied - cameraHeading) * 0.2f);
				AlignCameraReading(implied);
			}
		}
		else
		{
			headingSampleAnchor = Vector3.Zero;
		}
	}

	private void AlignCameraReading(float implied)
	{
		float? heading = CameraReader.Heading;
		if (heading.HasValue)
		{
			float raw = heading.GetValueOrDefault();
			Fit(raw, ref offsetSameSense, ref errorSameSense);
			Fit(0f - raw, ref offsetOppositeSense, ref errorOppositeSense);
			cameraSamples++;
			RememberCameraAlignment();
		}
		void Fit(float angle, ref float offset, ref float error)
		{
			float predicted = NormalizeAngle(angle + offset);
			float miss = MathF.Abs(NormalizeAngle(implied - predicted));
			error = ((error == float.MaxValue) ? miss : (error * 0.7f + miss * 0.3f));
			float target = NormalizeAngle(implied - angle);
			offset = ((cameraSamples == 0) ? target : NormalizeAngle(offset + NormalizeAngle(target - offset) * 0.4f));
		}
	}

	private void RememberCameraAlignment()
	{
		if (cameraSamples < 3)
		{
			return;
		}
		bool opposite = errorOppositeSense < errorSameSense;
		float offset = (opposite ? offsetOppositeSense : offsetSameSense);
		if (configuration.CameraOppositeSense == opposite)
		{
			float? cameraOffset = configuration.CameraOffset;
			if (cameraOffset.HasValue)
			{
				float stored = cameraOffset.GetValueOrDefault();
				if (MathF.Abs(NormalizeAngle(stored - offset)) < 0.02f)
				{
					return;
				}
			}
		}
		configuration.CameraOppositeSense = opposite;
		configuration.CameraOffset = offset;
		configuration.Save();
	}

	private void RestoreCameraAlignment()
	{
		float? cameraOffset = configuration.CameraOffset;
		if (!cameraOffset.HasValue)
		{
			return;
		}
		float offset = cameraOffset.GetValueOrDefault();
		bool? cameraOppositeSense = configuration.CameraOppositeSense;
		if (cameraOppositeSense.HasValue)
		{
			bool opposite = cameraOppositeSense == true;
			offsetSameSense = (opposite ? 0f : offset);
			offsetOppositeSense = (opposite ? offset : 0f);
			errorSameSense = (opposite ? 10f : 0f);
			errorOppositeSense = (opposite ? 0f : 10f);
			cameraSamples = 3;
			cameraOffset = CameraReader.Heading;
			if (cameraOffset.HasValue)
			{
				float raw = cameraOffset.GetValueOrDefault();
				cameraHeading = NormalizeAngle(opposite ? (0f - raw + offset) : (raw + offset));
			}
		}
	}

	private void UpdateStuckDetection(Vector3 playerPosition)
	{
		long now = Environment.TickCount64;
		if (stuckAnchorTick == 0L)
		{
			stuckAnchor = playerPosition;
			stuckAnchorTick = now;
		}
		else
		{
			if (now - stuckAnchorTick < 3000)
			{
				return;
			}
			float num = Vector3.Distance(playerPosition, stuckAnchor);
			stuckAnchor = playerPosition;
			stuckAnchorTick = now;
			if (!(num >= 0.7f))
			{
				if (recoveryAttempts >= 3)
				{
					Fail("Stopped - can't find a way through. Try somewhere the graph knows better.");
					return;
				}
				recoveryAttempts++;
				recoverLeft = !recoverLeft;
				recoveryUntilTick = now + 1200;
				phase = Phase.Recovering;
				Status = MovementStatus.Probing;
				StatusDetail = $"Stuck - working around it ({recoveryAttempts}/{3})...";
			}
		}
	}

	private void TickRecovering(Vector3 playerPosition)
	{
		if (Environment.TickCount64 < recoveryUntilTick)
		{
			float sidestep = LastRelativeBearing + (recoverLeft ? (-(float)Math.PI / 2f) : ((float)Math.PI / 2f));
			ApplyRawDirection(ToRawAxis(NormalizeAngle(sidestep)));
			return;
		}
		ReleaseAll();
		route = replan?.Invoke(finalDestination) ?? [finalDestination];
		routeIndex = 0;
		stuckAnchorTick = 0L;
		headingSampleAnchor = Vector3.Zero;
		phase = Phase.Steering;
		Status = MovementStatus.Running;
		StatusDetail = string.Empty;
	}

	private void Fail(string reason)
	{
		ReleaseAll();
		running = false;
		phase = Phase.Idle;
		Status = MovementStatus.Blocked;
		StatusDetail = reason;
	}

	private void ReadMoveMode()
	{
		try
		{
			uint current = default(uint);
			if (gameConfig.TryGet((UiControlOption)115, ref current))
			{
				ObservedMoveMode = current;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not read the movement mode", Array.Empty<object>());
		}
	}

	private void HoldCombo(MoveCombo combo)
	{
		ReleaseKeys();
		ushort[] keys = combo.Keys;
		for (int i = 0; i < keys.Length; i++)
		{
			KeyboardInput.Press(keys[i]);
		}
		heldCombo = combo;
		comboEngagedTick = Environment.TickCount64;
		headingSampleAnchor = Vector3.Zero;
	}

	private void ReleaseKeys()
	{
		MoveCombo? moveCombo = heldCombo;
		if (moveCombo.HasValue)
		{
			ushort[] keys = moveCombo.GetValueOrDefault().Keys;
			for (int i = 0; i < keys.Length; i++)
			{
				KeyboardInput.Release(keys[i]);
			}
		}
		heldCombo = null;
	}

	public void ReleaseAll()
	{
		movementOverride.Enabled = false;
		movementOverride.Direction = Vector2.Zero;
		ReleaseKeys();
		headingSampleAnchor = Vector3.Zero;
	}

	private static float NormalizeAngle(float radians)
	{
		while (radians > (float)Math.PI)
		{
			radians -= (float)Math.PI * 2f;
		}
		while (radians < -(float)Math.PI)
		{
			radians += (float)Math.PI * 2f;
		}
		return radians;
	}
}
