using Godot;

public partial class Rusher : Enemy
{
	private const float Speed = 200f;

	private PackedScene _explosionScene;
	private Vector2 _direction = Vector2.Down;

	public override void _Ready()
	{
		MaxHealth = 2;
		Points = 7500;

		base._Ready();

		_explosionScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/effects/explosion.tscn"
		);
	}

	public void Setup(Vector2 direction)
	{
		_direction = direction;
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += _direction * Speed * (float)delta;

		if (Position.Y < -300f || Position.Y > 1020f)
			QueueFree();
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
