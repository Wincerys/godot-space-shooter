using Godot;

public partial class PlayerWeapons : Node
{
	private const float FireCooldown = 0.18f;
	private const int MaxWeaponLevel = 4;
	private const float SpreadAngleDegrees = 12f;

	// Laser upgrade is permanent now, so each stack is a small nerfed
	// step rather than one big temporary jump -- capped so it can't
	// spiral into a near-zero cooldown.
	private const float LaserCooldownReductionPerStack = 0.12f;
	private const float MinLaserCooldownMultiplier = 0.45f;

	// Missiles are permanent once unlocked, so they only fire on every
	// Nth shot rather than every shot, to keep them from outclassing
	// the main gun now that they never expire.
	private const int MissileFireInterval = 3;

	[Signal]
	public delegate void WeaponLevelChangedEventHandler(int level);

	public int WeaponLevel { get; private set; } = 1;
	public bool MissilesUnlocked { get; private set; }

	private float _laserCooldownMultiplier = 1f;
	private int _shotsSinceLastMissile;

	private PackedScene _bulletScene;
	private PackedScene _missileScene;
	private Marker2D _firePoint;
	private AudioManager _audio;

	private float _fireTimer = 0f;

	public override void _Ready()
	{
		_bulletScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/projectiles/Bullet.tscn"
		);

		_missileScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/projectiles/missile.tscn"
		);

		_firePoint = GetNode<Marker2D>("../FirePoint");
		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");
	}

	public void UpdateWeapons(double delta)
	{
		_fireTimer -= (float)delta;

		float cooldown = FireCooldown * _laserCooldownMultiplier;

		if (Input.IsActionPressed("fire_primary") && _fireTimer <= 0f)
		{
			Fire();
			_fireTimer = cooldown;
		}
	}

	private void Fire()
	{
		foreach (float angleDegrees in GetFireAngles())
			FireBullet(angleDegrees);

		// One sound per volley, not per bullet -- otherwise a level-4
		// spread fires four overlapping copies of the same sample.
		_audio?.PlayPlayerShoot();

		if (MissilesUnlocked)
		{
			_shotsSinceLastMissile++;
			if (_shotsSinceLastMissile >= MissileFireInterval)
			{
				FireMissile();
				_shotsSinceLastMissile = 0;
			}
		}
	}

	private float[] GetFireAngles()
	{
		return WeaponLevel switch
		{
			1 => new[] { 0f },
			2 => new[] { -SpreadAngleDegrees, SpreadAngleDegrees },
			3 => new[] { -SpreadAngleDegrees, 0f, SpreadAngleDegrees },
			_ => new[] { -SpreadAngleDegrees * 1.5f, -SpreadAngleDegrees * 0.5f, SpreadAngleDegrees * 0.5f, SpreadAngleDegrees * 1.5f }
		};
	}

	private void FireBullet(float angleDegrees)
	{
		Bullet bullet = _bulletScene.Instantiate<Bullet>();
		bullet.GlobalPosition = _firePoint.GlobalPosition;
		bullet.Direction = Vector2.Up.Rotated(Mathf.DegToRad(angleDegrees));

		GetTree().CurrentScene.AddChild(bullet);
	}

	private void FireMissile()
	{
		if (_missileScene == null)
			return;

		Missile missile = _missileScene.Instantiate<Missile>();
		missile.GlobalPosition = _firePoint.GlobalPosition;
		missile.Direction = Vector2.Up;

		// Colour row tracks weapon level, so an upgraded ship visibly
		// fires better missiles.
		missile.Tier = Mathf.Clamp(WeaponLevel - 1, 0, 2);

		GetTree().CurrentScene.AddChild(missile);
	}

	// PUWeapon -- permanent, capped at MaxWeaponLevel.
	public void LevelUp()
	{
		WeaponLevel = Mathf.Min(WeaponLevel + 1, MaxWeaponLevel);
		EmitSignal(SignalName.WeaponLevelChanged, WeaponLevel);
	}

	// PULaser -- permanent fire-rate increase, small nerfed step per pickup.
	public void UpgradeLaser()
	{
		_laserCooldownMultiplier = Mathf.Max(
			_laserCooldownMultiplier - LaserCooldownReductionPerStack,
			MinLaserCooldownMultiplier
		);
	}

	// PUMissil -- permanent, but only fires every few shots so it doesn't
	// dominate now that it never expires.
	public void UnlockMissiles()
	{
		MissilesUnlocked = true;
	}
}
