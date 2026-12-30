using Godot;

// Drifts steadily down-screen on a slight diagonal, absorbing a lot of
// damage. Comes in three grades, like the asteroids -- higher grades are
// tougher and worth more. Doesn't shoot; it's a wall you have to break
// or dodge.
public partial class Loner : Enemy
{
	public enum LonerGrade
	{
		A,
		B,
		C
	}

	private const float BaseSpeed = 90f;
	private const float AnimationFps = 12f;
	private const int FrameColumns = 4;
	private const int FrameRows = 4;

	[Export] public LonerGrade Grade { get; set; } = LonerGrade.A;

	private Sprite2D _sprite;
	private CollisionShape2D _collision;
	private PackedScene _explosionScene;

	private Vector2 _velocity;
	private float _frameTimer;

	public void Setup(LonerGrade grade, Vector2 velocity)
	{
		Grade = grade;
		_velocity = velocity;
	}

	public override void _Ready()
	{
		_sprite = GetNode<Sprite2D>("LonerSprite");
		_collision = GetNode<CollisionShape2D>("CollisionShape2D");

		ConfigureGrade();
		base._Ready();

		if (_velocity == Vector2.Zero)
			_velocity = Vector2.Down * BaseSpeed;

		_explosionScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/effects/explosion.tscn");
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += _velocity * (float)delta;
		Animate((float)delta);

		if (Position.Y > 850f || Position.X < -150f || Position.X > 1110f)
			QueueFree();
	}

	private void ConfigureGrade()
	{
		switch (Grade)
		{
			case LonerGrade.A:
				MaxHealth = 4;
				Points = 8000;
				ContactDamage = 20;
				SetSprite("res://assets/24bit/LonerA.png");
				break;

			case LonerGrade.B:
				MaxHealth = 7;
				Points = 14000;
				ContactDamage = 25;
				SetSprite("res://assets/24bit/LonerB.png");
				break;

			case LonerGrade.C:
				MaxHealth = 11;
				Points = 22000;
				ContactDamage = 30;
				SetSprite("res://assets/24bit/LonerC.png");
				break;
		}

		var shape = new CircleShape2D { Radius = 26f };
		_collision.Shape = shape;
	}

	private void SetSprite(string path)
	{
		_sprite.Texture = ResourceLoader.Load<Texture2D>(path);
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;
		_sprite.Frame = 0;
	}

	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_sprite.Frame = (_sprite.Frame + 1) % (FrameColumns * FrameRows);
	}

	protected override void Die()
	{
		HandleDeath();

		Explosion explosion = _explosionScene.Instantiate<Explosion>();
		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition;

		QueueFree();
	}
}