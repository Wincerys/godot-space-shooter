using Godot;

public partial class PlayerVisuals : Node
{
	private const float FlashInterval = 0.08f;
	private const float FlashOpacity = 0.15f;
	private Player _player;
	private PackedScene _hitExplosionScene;
	private Color _normalModulate;
	private bool _isInvulnerable;
	private float _flashTime;

	private AnimatedSprite2D _playerSprite;

	private AnimatedSprite2D _leftMainThruster;
	private AnimatedSprite2D _rightMainThruster;

	private AnimatedSprite2D _topLeftThruster;
	private AnimatedSprite2D _topRightThruster;
	private AnimatedSprite2D _bottomLeftThruster;
	private AnimatedSprite2D _bottomRightThruster;

	private Vector2 _leftThrusterNormalPosition;
	private Vector2 _rightThrusterNormalPosition;

	private float _lastHorizontalDirection = 0f;

	private const float ThrusterShortenAmount = 15f;
	private const float ThrusterMoveSpeed = 10f;

	public override void _Ready()
	{
		_player = GetParent<Player>();
		_normalModulate = _player.Modulate;
		_hitExplosionScene = ResourceLoader.Load<PackedScene>("res://scenes/effects/explosion.tscn");
		_player.InvulnerabilityChanged += OnInvulnerabilityChanged;
		_player.DamageTaken += OnDamageTaken;

		_playerSprite =
			GetNode<AnimatedSprite2D>("../PlayerSprite");

		_leftMainThruster =
			GetNode<AnimatedSprite2D>("../Thrusters/LeftMainThruster");

		_rightMainThruster =
			GetNode<AnimatedSprite2D>("../Thrusters/RightMainThruster");

		_topLeftThruster =
			GetNode<AnimatedSprite2D>("../Thrusters/TopLeftThruster");

		_topRightThruster =
			GetNode<AnimatedSprite2D>("../Thrusters/TopRightThruster");

		_bottomLeftThruster =
			GetNode<AnimatedSprite2D>("../Thrusters/BottomLeftThruster");

		_bottomRightThruster =
			GetNode<AnimatedSprite2D>("../Thrusters/BottomRightThruster");

		_leftThrusterNormalPosition =
			_leftMainThruster.Position;

		_rightThrusterNormalPosition =
			_rightMainThruster.Position;

		_playerSprite.Play("idle");

		HideDirectionalThrusters();
	}

	public void UpdateVisuals(Vector2 direction, double delta)
	{
		if (_isInvulnerable)
		{
			_flashTime += (float)delta;
			float alpha = Mathf.FloorToInt(_flashTime / FlashInterval) % 2 == 0 ? FlashOpacity : 1f;
			_player.Modulate = _normalModulate * new Color(1f, 1f, 1f, alpha);
		}

		UpdateBanking(direction);
		UpdateRearThrusters(direction, delta);
		UpdateDirectionalThrusters(direction);
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(_player))
		{
			_player.InvulnerabilityChanged -= OnInvulnerabilityChanged;
			_player.DamageTaken -= OnDamageTaken;
			_player.Modulate = _normalModulate;
		}
	}

	private void OnInvulnerabilityChanged(bool active)
	{
		_isInvulnerable = active;
		_flashTime = 0f;
		_player.Modulate = active
			? _normalModulate * new Color(1f, 1f, 1f, FlashOpacity)
			: _normalModulate;
	}

	private void OnDamageTaken(Vector2 hitPosition, bool lethal)
	{
		Node scene = GetTree().CurrentScene;
		Explosion explosion = _hitExplosionScene.Instantiate<Explosion>();
		explosion.Position = scene is Node2D parent ? parent.ToLocal(hitPosition) : hitPosition;
		explosion.Scale = Vector2.One * (lethal ? 4f : 1.5f);
		explosion.ZIndex = 10;
		// Damage is reported during collision processing, so add the effect afterwards.
		scene.CallDeferred(Node.MethodName.AddChild, explosion);
	}

	private void UpdateBanking(Vector2 direction)
	{
		if (direction.X < 0)
		{
			if (_lastHorizontalDirection != -1f)
			{
				_playerSprite.Play("bank_left");
			}

			_lastHorizontalDirection = -1f;
		}
		else if (direction.X > 0)
		{
			if (_lastHorizontalDirection != 1f)
			{
				_playerSprite.Play("bank_right");
			}

			_lastHorizontalDirection = 1f;
		}
		else
		{
			if (_lastHorizontalDirection < 0)
			{
				_playerSprite.PlayBackwards("bank_left");
			}
			else if (_lastHorizontalDirection > 0)
			{
				_playerSprite.PlayBackwards("bank_right");
			}

			_lastHorizontalDirection = 0f;
		}
	}

	private void UpdateRearThrusters(Vector2 direction, double delta)
	{
		Vector2 leftTarget = _leftThrusterNormalPosition;
		Vector2 rightTarget = _rightThrusterNormalPosition;

		if (direction.Y > 0)
		{
			leftTarget.Y -= ThrusterShortenAmount;
			rightTarget.Y -= ThrusterShortenAmount;
		}

		float smoothAmount =
			Mathf.Clamp(ThrusterMoveSpeed * (float)delta, 0f, 1f);

		_leftMainThruster.Position =
			_leftMainThruster.Position.Lerp(leftTarget, smoothAmount);

		_rightMainThruster.Position =
			_rightMainThruster.Position.Lerp(rightTarget, smoothAmount);
	}

	private void UpdateDirectionalThrusters(Vector2 direction)
	{
		HideDirectionalThrusters();

		// Moving left: fire right-side thrusters
		if (direction.X < 0)
		{
			_topRightThruster.Visible = true;
			_bottomRightThruster.Visible = true;
		}

		// Moving right: fire left-side thrusters
		if (direction.X > 0)
		{
			_topLeftThruster.Visible = true;
			_bottomLeftThruster.Visible = true;
		}

		// Moving up: fire bottom thrusters
		if (direction.Y < 0)
		{
			_bottomLeftThruster.Visible = true;
			_bottomRightThruster.Visible = true;
		}

		// Moving down: fire top thrusters
		if (direction.Y > 0)
		{
			_topLeftThruster.Visible = true;
			_topRightThruster.Visible = true;
		}
	}

	private void HideDirectionalThrusters()
	{
		_topLeftThruster.Visible = false;
		_topRightThruster.Visible = false;
		_bottomLeftThruster.Visible = false;
		_bottomRightThruster.Visible = false;
	}
}
