using Godot;

public partial class Player : CharacterBody2D
{
	private const float BaseSpeed = 437.1f;

	// Speed pickup is permanent now, so each stack is a small nerfed
	// step rather than one big temporary multiplier -- capped so it
	// can't spiral out of control over a long run.
	private const float SpeedBoostIncrement = 0.08f;
	private const float MaxSpeedMultiplier = 1.4f;

	private const float DashDistance = 90f;
	private const float HitInvulnerabilityDuration = 0.8f;
	private const float RespawnInvulnerabilityDuration = 0.8f;
	private static readonly Vector2 RespawnPosition = new(480f, 640f);
	private const float HitEffectOffset = 30f;

	[Signal]
	public delegate void HealthChangedEventHandler(int health, int maxHealth);

	[Signal]
	public delegate void LivesChangedEventHandler(int lives);

	[Signal]
	public delegate void PlayerDiedEventHandler();

	[Signal]
	public delegate void InvulnerabilityChangedEventHandler(bool active);

	[Signal]
	public delegate void DamageTakenEventHandler(Vector2 hitPosition, bool lethal);

	public int MaxHealth { get; private set; } = 100;
	public int Health { get; private set; }

	public int MaxLives { get; private set; } = 3;
	public int Lives { get; private set; }

	public bool IsInvulnerable { get; private set; }
	public PlayerWeapons Weapons => _playerWeapons;

	private float _speedMultiplier = 1f;
	private float _invulnerabilityRemaining;

	private PlayerVisuals _playerVisuals;
	private PlayerWeapons _playerWeapons;
	private AudioManager _audio;

	// Escort slots, filled by the Clone and Wingtip pickups. Capped so
	// the screen can't fill with companions on a long run.
	private const int MaxClones = 2;
	private const int MaxWingtips = 2;

	private static readonly Vector2[] CloneOffsets =
	{
		new(-52f, 26f),
		new(52f, 26f)
	};

	private static readonly Vector2[] WingtipOffsets =
	{
		new(-25.5f, 5.1f),
		new(25.5f, 5.1f)
	};

	private readonly Godot.Collections.Array<Node2D> _clones = new();
	private readonly Godot.Collections.Array<Node2D> _wingtips = new();

	public override void _Ready()
	{
		Health = MaxHealth;
		Lives = MaxLives;

		AddToGroup("player");
		CollisionMask |= 32;
		MotionMode = MotionModeEnum.Floating;
		PlatformFloorLayers = 0;
		PlatformWallLayers = 0;

		_playerVisuals = GetNode<PlayerVisuals>("PlayerVisuals");
		_playerWeapons = GetNode<PlayerWeapons>("PlayerWeapons");
		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsInvulnerable)
		{
			_invulnerabilityRemaining -= (float)delta;
			if (_invulnerabilityRemaining <= 0f)
			{
				IsInvulnerable = false;
				EmitSignal(SignalName.InvulnerabilityChanged, false);
			}
		}

		Vector2 direction = Input.GetVector(
			"move_left",
			"move_right",
			"move_up",
			"move_down"
		);

		ResolveForegroundOverlap();
		Velocity = direction * (BaseSpeed * _speedMultiplier);
		MoveAndSlide();

		ClampToPlayArea();
		ResolveForegroundOverlap();

		_playerVisuals.UpdateVisuals(direction, delta);
		_playerWeapons.UpdateWeapons(delta);
	}

	// Scrolling static bodies can enter a stationary ship before MoveAndSlide
	// can recover it, especially where a side gap closes against the viewport.
	public void ResolveForegroundOverlap()
	{
		if (!OverlapsForeground(Vector2.Zero, -0.5f)) return;
		Vector2 original = GlobalPosition;
		float inward = original.X < 480f ? 1f : -1f;
		// Prefer the nearest clear position toward the centre, at the same Y.
		for (float distance = 4f; distance <= 900f; distance += 4f)
		{
			Vector2 candidate = new(original.X + inward * distance, original.Y);
			if (candidate.X < 35f || candidate.X > 925f) break;
			if (OverlapsForeground(candidate - original, 4f)) continue;
			GlobalPosition = candidate;
			Velocity = Vector2.Zero;
			return;
		}
	}

	private bool OverlapsForeground(Vector2 offset, float margin)
	{
		var space = GetWorld2D().DirectSpaceState;
		var query = new PhysicsShapeQueryParameters2D
		{
			CollisionMask = 32, CollideWithBodies = true,
			CollideWithAreas = false, Margin = margin
		};
		// Use the body's actual shapes: Godot decomposes concave collision
		// polygons into convex pieces. Check every piece, with its local transform.
		foreach (uint owner in GetShapeOwners())
		{
			if (IsShapeOwnerDisabled(owner)) continue;
			Transform2D transform = GlobalTransform * ShapeOwnerGetTransform(owner);
			transform.Origin += offset;
			query.Transform = transform;
			for (int i = 0; i < ShapeOwnerGetShapeCount(owner); i++)
			{
				query.Shape = ShapeOwnerGetShape(owner, i);
				if (space.IntersectShape(query, 1).Count > 0) return true;
			}
		}
		return false;
	}

	public void TakeDamage(int damage)
	{
		TakeDamageFrom(damage, GlobalPosition);
	}

	public void TakeDamageFrom(int damage, Vector2 sourcePosition)
	{
		if (damage <= 0 || Lives <= 0 || IsInvulnerable)
			return;

		ActivateInvulnerability(HitInvulnerabilityDuration);
		Health -= damage;
		Health = Mathf.Max(Health, 0);
		bool lethal = Health == 0;
		Vector2 hitPosition = lethal
			? GlobalPosition
			: GlobalPosition + (sourcePosition - GlobalPosition).LimitLength(HitEffectOffset);
		EmitSignal(SignalName.DamageTaken, hitPosition, lethal);
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);

		// Only on a survivable hit -- a lethal one goes straight to the
		// death sound in Die(), so they don't stack on the same frame.
		if (!lethal)
			_audio?.PlayPlayerHit();

		if (Health <= 0)
			Die();
	}

	// PUShield -- restores energy, capped at max.
	public void Heal(int amount)
	{
		Health = Mathf.Min(Health + amount, MaxHealth);
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
	}

	// PULife -- extra life. Only ever granted via Enemy's rare kill-drop
	// chance, never the passive field spawner.
	public void AddLife()
	{
		Lives++;
		EmitSignal(SignalName.LivesChanged, Lives);
	}

	// PUSpeed -- permanent, small nerfed step per pickup, capped.
	public void ApplySpeedBoost()
	{
		_speedMultiplier = Mathf.Min(_speedMultiplier + SpeedBoostIncrement, MaxSpeedMultiplier);
	}

	// Hits, respawns, and defensive pickups share protection and visual feedback.
	public void ActivateInvulnerability(float duration)
	{
		if (duration <= 0f || Lives <= 0)
			return;

		// A shorter effect must not cut an existing pickup's protection short.
		_invulnerabilityRemaining = Mathf.Max(_invulnerabilityRemaining, duration);
		if (IsInvulnerable)
			return;

		IsInvulnerable = true;
		EmitSignal(SignalName.InvulnerabilityChanged, true);
	}

	// PUDive -- brief invulnerability plus an instant burst of distance,
	// rather than a temporary speed multiplier (that's what PUSpeed is
	// for now that it's a permanent stat).
	public void Dash(float duration)
	{
		Vector2 direction = Velocity.LengthSquared() > 1f ? Velocity.Normalized() : Vector2.Up;
		MoveAndCollide(direction * DashDistance);
		ClampToPlayArea();

		_audio?.PlayPlayerDash();
		ActivateInvulnerability(duration);
	}

	// PUWeapon -- permanent weapon level up.
	public void UpgradeWeapon() => _playerWeapons?.LevelUp();

	// PULaser -- permanent, nerfed fire-rate increase.
	public void UpgradeLaser() => _playerWeapons?.UpgradeLaser();

	// PUMissil -- permanent, nerfed extra projectile.
	public void UnlockMissiles() => _playerWeapons?.UnlockMissiles();

	// Clone pickup -- adds a trailing escort that fires alongside you.
	public void AddCloneDrone()
	{
		PruneFreed(_clones);

		if (_clones.Count >= MaxClones)
			return;

		var scene = ResourceLoader.Load<PackedScene>("res://scenes/player/clonedrone.tscn");

		if (scene == null)
		{
			GD.PushWarning("Player: missing res://scenes/player/clonedrone.tscn");
			return;
		}

		CloneDrone drone = scene.Instantiate<CloneDrone>();
		int slot = FindFreeEscortSlot(_clones, MaxClones);
		drone.SetMeta("escort_slot", slot);
		drone.Setup(this, CloneOffsets[slot]);

		// Parented to the scene, not the player, so the escort keeps its
		// own world position and can lag behind during turns.
		GetTree().CurrentScene.AddChild(drone);
		_clones.Add(drone);
	}

	// Wingtips pickup -- bolts a side pod on that fires angled shots.
	public void AddWingtips()
	{
		PruneFreed(_wingtips);

		if (_wingtips.Count >= MaxWingtips)
			return;

		var scene = ResourceLoader.Load<PackedScene>("res://scenes/player/wingtip.tscn");

		if (scene == null)
		{
			GD.PushWarning("Player: missing res://scenes/player/wingtip.tscn");
			return;
		}

		Wingtip wingtip = scene.Instantiate<Wingtip>();
		int slot = FindFreeEscortSlot(_wingtips, MaxWingtips);
		wingtip.SetMeta("escort_slot", slot);
		wingtip.Setup(this, WingtipOffsets[slot]);

		GetTree().CurrentScene.AddChild(wingtip);
		_wingtips.Add(wingtip);
	}

	private static int FindFreeEscortSlot(Godot.Collections.Array<Node2D> escorts, int count)
	{
		for (int slot = 0; slot < count; slot++)
		{
			bool occupied = false;
			foreach (Node2D escort in escorts)
				if (escort.GetMeta("escort_slot", -1).AsInt32() == slot)
					occupied = true;
			if (!occupied)
				return slot;
		}
		return 0;
	}

	// Escorts free themselves when the run ends; drop the stale handles
	// so a freed slot can be refilled by a later pickup.
	private static void PruneFreed(Godot.Collections.Array<Node2D> list)
	{
		for (int i = list.Count - 1; i >= 0; i--)
		{
			if (!IsInstanceValid(list[i]) || list[i].IsQueuedForDeletion())
				list.RemoveAt(i);
		}
	}

	private void ClampToPlayArea()
	{
		Position = new Vector2(
			Mathf.Clamp(Position.X, 35f, 925f),
			Mathf.Clamp(Position.Y, 40f, 672f)
		);
	}

	private void Die()
	{
		Lives--;
		EmitSignal(SignalName.LivesChanged, Lives);
		_audio?.PlayPlayerDeath();

		if (Lives > 0)
		{
			Respawn();
		}
		else
		{
			EmitSignal(SignalName.PlayerDied);
		}
	}

	private void Respawn()
	{
		Position = RespawnPosition;
		Velocity = Vector2.Zero;
		Health = MaxHealth;
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		ActivateInvulnerability(RespawnInvulnerabilityDuration);
		_audio?.PlayPlayerRespawn();
	}
}
