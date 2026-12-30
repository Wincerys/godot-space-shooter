using Godot;

public partial class AsteroidDust : Node2D
{
	private const float AnimationFps = 24f;

	private Sprite2D _sprite;
	private Vector2 _velocity;

	private float _frameTimer;
	private int _frame;

	public void Setup(bool green, Vector2 velocity)
	{
		_velocity = velocity;

		_sprite = GetNode<Sprite2D>("DustSprite");

		string texture = green ? "GDust" : "SDust";

		_sprite.Texture = ResourceLoader.Load<Texture2D>(
			$"res://assets/24bit/{texture}.png"
		);

		_sprite.Hframes = 8;
		_sprite.Vframes = 2;
		_sprite.Frame = 0;
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		Position += _velocity * dt;

		_frameTimer += dt;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_frame++;

		if (_frame >= 16)
		{
			QueueFree();
			return;
		}

		_sprite.Frame = _frame;
	}
}
