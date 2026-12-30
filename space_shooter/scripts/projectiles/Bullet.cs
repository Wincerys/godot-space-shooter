using Godot;

public partial class Bullet : Area2D
{
	private const float Speed = 700f;

	[Export] public int Damage { get; set; } = 1;
	[Export] public Vector2 Direction { get; set; } = Vector2.Up;

	public override void _PhysicsProcess(double delta)
	{
		Position += Direction * Speed * (float)delta;

		if (Position.Y < -50f || Position.Y > 800f || Position.X < -100f || Position.X > 1100f)
			QueueFree();
	}
}