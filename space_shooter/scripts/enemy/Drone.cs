using Godot;

public partial class Drone : Enemy
{
	private const float DownSpeed = 160f;
	private const float SideSpeed = 5f;
	private const float SideDistance = 40f;
	private const float ShotWarningDuration = 0.3f;
	private const float MinimumTargetDistance = 140f;

	private PackedScene _explosionScene;
	private PackedScene _enemyBulletScene;
	private Player _player;
	private Polygon2D _shotCue;
	private float _shotTimer;

	private float _startX;
	private float _phase;
	private float _time;

	public override void _Ready()
	{
		base._Ready();

		_startX = Position.X;

		_explosionScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/effects/explosion.tscn"
		);
		_enemyBulletScene = ResourceLoader.Load<PackedScene>("res://scenes/projectiles/enemybullet.tscn");
		_player = GetTree().GetFirstNodeInGroup("player") as Player;
		_shotCue = GetNode<Polygon2D>("ShotCue");
		_shotTimer = (float)GD.RandRange(0.8, 1.5);
	}

	public void Setup(float phase)
	{
		_phase = phase;
	}

	public override void _PhysicsProcess(double delta)
	{
		_time += (float)delta;

		Position = new Vector2(
			_startX + Mathf.Sin(_time * SideSpeed + _phase) * SideDistance,
			Position.Y + DownSpeed * (float)delta
		);

		if (Position.Y > 800f)
		{
			QueueFree();
			return;
		}

		UpdateShooting((float)delta);
	}

	private void UpdateShooting(float delta)
	{
		// Only shoot while visible and well above the player, leaving time to dodge.
		if (IsDying || !IsInstanceValid(_player) || _player.Lives <= 0 ||
			!GetViewportRect().Grow(-24f).HasPoint(GlobalPosition) ||
			_player.GlobalPosition.Y - GlobalPosition.Y < MinimumTargetDistance)
		{
			_shotCue.Visible = false;
			_shotTimer = Mathf.Max(_shotTimer, 0.8f);
			return;
		}

		_shotTimer -= delta;
		_shotCue.Visible = _shotTimer <= ShotWarningDuration;

		if (_shotTimer > 0f)
			return;

		EnemyBullet bullet = _enemyBulletScene.Instantiate<EnemyBullet>();
		Vector2 muzzlePosition = _shotCue.GlobalPosition;
		bullet.Direction = (_player.GlobalPosition - muzzlePosition).Normalized();

		Node scene = GetTree().CurrentScene;
		bullet.Position = scene is Node2D parent ? parent.ToLocal(muzzlePosition) : muzzlePosition;
		scene.AddChild(bullet);

		_shotCue.Visible = false;
		_shotTimer = (float)GD.RandRange(2.0, 3.0);
	}

	// Explosion
	protected override void Die()
	{
		HandleDeath();

		Explosion explosion = _explosionScene.Instantiate<Explosion>();

		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition;

		QueueFree();
	}
}
