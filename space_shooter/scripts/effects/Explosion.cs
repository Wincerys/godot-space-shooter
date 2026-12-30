using Godot;

public partial class Explosion : Node2D
{
	private AnimatedSprite2D _explosionSprite;

	public override void _Ready()
	{
		_explosionSprite = GetNode<AnimatedSprite2D>("ExplosionSprite");
		_explosionSprite.AnimationFinished += OnAnimationFinished;
	}

	private void OnAnimationFinished()
	{
		QueueFree();
	}
}
