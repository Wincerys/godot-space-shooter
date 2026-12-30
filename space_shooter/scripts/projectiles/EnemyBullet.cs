using Godot;

public partial class EnemyBullet : Area2D
{
	public bool BlocksStageClear { get; set; } = true;
	[Export] public int Damage { get; set; } = 10;
	[Export] public float Speed { get; set; } = 340f;
	[Export] public Vector2 Direction { get; set; } = Vector2.Down;

	private const float MaxLifetime = 6f;
	private Sprite2D _sprite;
	private float _age;
	private bool _consumed;

	public override void _Ready()
	{
		AddToGroup(LevelManager.ThreatGroup);
		_sprite = GetNode<Sprite2D>("BulletSprite");
		Direction = Direction.IsZeroApprox() ? Vector2.Down : Direction.Normalized();
		BodyEntered += OnBodyEntered;
	}

	public override void _PhysicsProcess(double delta)
	{
		_age += (float)delta;
		Position += Direction * Speed * (float)delta;
		_sprite.Frame = (int)(_age * 12f) % _sprite.Hframes;

		if (_age >= MaxLifetime || !GetViewportRect().Grow(64f).HasPoint(GlobalPosition))
			QueueFree();
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_consumed || body is not Player player)
			return;

		_consumed = true;
		player.TakeDamageFrom(Damage, GlobalPosition);
		// Protected players still consume the shot, without another hit effect.
		QueueFree();
	}
}
