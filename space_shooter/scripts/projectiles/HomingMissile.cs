using Godot;

// Seeking missile. Acquires the nearest enemy and curves toward it at a
// limited turn rate, so it can still be outrun or dodged rather than
// being a guaranteed hit.
//
// Extends Bullet so Enemy.OnAreaEntered's `is Bullet` test picks it up
// with no change to Enemy.cs.
//
// HomProjc.png is 4x2 frames of 16x16 -- eight fixed headings. The
// sprite is never rotated; the nearest heading is picked instead, which
// keeps the chunky look of the original art.
public partial class HomingMissile : Bullet
{
	private const float LaunchSpeed = 260f;
	private const float MaxSpeed = 560f;
	private const float Acceleration = 420f;
	private const float TurnRateDegrees = 220f;
	private const float RetargetInterval = 0.25f;
	private const int DirectionFrames = 8;

	// Flies straight briefly before seeking, so a volley fans out from
	// the ship instead of all bending at once from the muzzle.
	private const float SeekDelay = 0.15f;

	private Sprite2D _sprite;
	private Node2D _target;
	private float _speed = LaunchSpeed;
	private float _age;
	private float _retargetTimer;

	public override void _Ready()
	{
		Damage = 4;

		_sprite = GetNode<Sprite2D>("MissileSprite");
		_sprite.Hframes = 4;
		_sprite.Vframes = 2;

		Direction = Direction.IsZeroApprox() ? Vector2.Up : Direction.Normalized();

		AcquireTarget();
		UpdateFrame();
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_age += dt;

		Seek(dt);

		_speed = Mathf.Min(_speed + Acceleration * dt, MaxSpeed);
		Position += Direction * _speed * dt;

		UpdateFrame();

		if (Position.Y < -80f || Position.Y > 840f ||
			Position.X < -120f || Position.X > 1080f)
		{
			QueueFree();
		}
	}

	private void Seek(float delta)
	{
		if (_age < SeekDelay)
			return;

		// Re-acquire periodically rather than every frame: cheaper, and
		// it stops the missile flipping between two equidistant targets.
		_retargetTimer -= delta;

		if (!IsInstanceValid(_target) || _retargetTimer <= 0f)
		{
			AcquireTarget();
			_retargetTimer = RetargetInterval;
		}

		if (!IsInstanceValid(_target))
			return;

		Vector2 desired = (_target.GlobalPosition - GlobalPosition).Normalized();

		// Cap how far it can turn per frame so it arcs instead of
		// snapping straight onto the target.
		float maxTurn = Mathf.DegToRad(TurnRateDegrees) * delta;
		float angleTo = Direction.AngleTo(desired);
		float turn = Mathf.Clamp(angleTo, -maxTurn, maxTurn);

		Direction = Direction.Rotated(turn).Normalized();
	}

	private void AcquireTarget()
	{
		_target = null;
		float closest = float.MaxValue;

		foreach (Node node in GetTree().GetNodesInGroup(LevelManager.ThreatGroup))
		{
			// ThreatGroup also contains indestructible hazards such as
			// MetalAsteroid, which bullets simply despawn against.
			// Targeting those would waste the missile, so only seek
			// things that can actually be killed.
			if (node is not Enemy threat || !IsInstanceValid(threat) || threat.IsQueuedForDeletion())
				continue;

			// Ignore anything already behind the missile -- chasing a
			// target it has passed looks wrong and wastes the shot.
			Vector2 toThreat = threat.GlobalPosition - GlobalPosition;

			if (toThreat.Dot(Direction) <= 0f)
				continue;

			float distance = toThreat.LengthSquared();

			if (distance < closest)
			{
				closest = distance;
				_target = threat;
			}
		}
	}

	// Snap to the nearest of the eight drawn headings.
	private void UpdateFrame()
	{
		float angle = Mathf.PosMod(
			Vector2.Up.AngleTo(Direction) + Mathf.Tau, Mathf.Tau);

		int frame = Mathf.RoundToInt(angle / Mathf.Tau * DirectionFrames) % DirectionFrames;
		_sprite.Frame = frame;
	}
}