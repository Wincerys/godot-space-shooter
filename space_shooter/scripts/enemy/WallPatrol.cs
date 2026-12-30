using Godot;

// Local movement along the inward-facing vertical edge of a scrolling wall.
// Parenting carries the enemy with its formation, including offscreen cleanup.
public sealed class WallPatrol
{
	private readonly ForegroundObstacle _wall;
	private readonly bool _leftWall;
	private readonly float _mountOffset;
	private readonly float _supportHalfHeight;
	private readonly float _top;
	private readonly float _bottom;
	private float _x;
	private float _y;
	private float _direction = 1f;
	private bool _returningUpstream;

	public WallPatrol(ForegroundObstacle wall, bool leftWall, float mountOffset = 16f, float supportHalfHeight = 0f)
	{
		_wall = wall;
		_leftWall = leftWall;
		_mountOffset = mountOffset;
		_supportHalfHeight = supportHalfHeight;
		TryGetSpawnY(wall, out _y);
		_top = 28f;
		_bottom = wall.GetChild<Sprite2D>(0).Texture.GetHeight() - 28f;
		_x = PatrolEdgeAt(_y) + (leftWall ? _mountOffset : -_mountOffset);

	}

	public void Move(Enemy enemy, float speed, float delta)
	{
		if (speed > 0f && delta > 0f)
		{
			// Reverse across a broad screen band, rather than hovering at one
			// threshold. Crawl upstream near the bottom to prolong the encounter.
			if (enemy.GlobalPosition.Y > 520f && !_returningUpstream)
			{
				_direction = -1f;
				_returningUpstream = true;
			}
			else if (enemy.GlobalPosition.Y < 160f)
			{
				_direction = 1f;
				_returningUpstream = false;
			}
			if (_y <= _top) _direction = 1f;
			else if (_y >= _bottom) _direction = -1f;

			float requested = _y + _direction * Mathf.Min(speed, 70f) * delta;
			float target = Mathf.Clamp(requested, _top, _bottom);
			foreach (Node child in _wall.GetChildren())
			{
				if (child is not Enemy other || other == enemy || other.IsQueuedForDeletion())
					continue;
				if (_direction > 0f && other.Position.Y >= _y)
					target = Mathf.Min(target, Mathf.Max(_y, other.Position.Y - 72f));
				if (_direction < 0f && other.Position.Y <= _y)
					target = Mathf.Max(target, Mathf.Min(_y, other.Position.Y + 72f));
			}
			if (!Mathf.IsEqualApprox(target, requested)) _direction = -_direction;
			_y = target;
			_x = PatrolEdgeAt(_y) + (_leftWall ? _mountOffset : -_mountOffset);
		}
		enemy.Position = new Vector2(_x, _y);
	}

	// Anticipate nearby protrusions with a shallow approach instead of snapping
	// horizontally at every small rock or tile seam. Never cut into the outline.
	private float PatrolEdgeAt(float y)
	{
		float result = EdgeAt(y);
		for (int offset = -96; offset <= 96; offset += 2)
		{
			float sample = EdgeAt(Mathf.Clamp(y + offset, 28f, _bottom));
			float ramp = Mathf.Max(0f, Mathf.Abs(offset) - _supportHalfHeight) * 0.7f;
			result = _leftWall ? Mathf.Max(result, sample - ramp) : Mathf.Min(result, sample + ramp);
		}
		return result;
	}

	public void AlignToSurface(Enemy enemy, Sprite2D sprite)
	{
		float above = Mathf.Max(1f, _y - 32f);
		float below = Mathf.Min(_bottom + 27f, _y + 32f);
		float angle = -Mathf.Atan((EdgeAt(below) - EdgeAt(above)) / (below - above));
		sprite.Rotation = angle;
		_x = _leftWall ? float.NegativeInfinity : float.PositiveInfinity;
		for (int sample = -2; sample <= 2; sample++)
		{
			Vector2 mount = new Vector2(_leftWall ? -_mountOffset : _mountOffset, sample * _supportHalfHeight / 2f).Rotated(angle);
			float candidate = EdgeAt(Mathf.Clamp(_y + mount.Y, 1f, _bottom + 27f)) - mount.X;
			_x = _leftWall ? Mathf.Max(_x, candidate) : Mathf.Min(_x, candidate);
		}
		enemy.Position = new Vector2(_x, _y);
	}

	private float EdgeAt(float y)
	{
		if (_wall.GetParent() is ForegroundScenery scenery)
			return _wall.ToLocal(new Vector2(scenery.SmoothEdgeX(_leftWall, _wall.ToGlobal(new Vector2(0f, y)).Y), _wall.GlobalPosition.Y)).X;
		float edge = _leftWall ? float.NegativeInfinity : float.PositiveInfinity;
		foreach (Node child in _wall.GetChildren())
		{
			if (child is not CollisionPolygon2D shape) continue;
			Vector2[] polygon = shape.Polygon;
			for (int i = 0; i < polygon.Length; i++)
			{
				Vector2 a = shape.Position + polygon[i];
				Vector2 b = shape.Position + polygon[(i + 1) % polygon.Length];
				if ((a.Y <= y && b.Y > y) || (b.Y <= y && a.Y > y))
				{
					float x = Mathf.Lerp(a.X, b.X, (y - a.Y) / (b.Y - a.Y));
					edge = _leftWall ? Mathf.Max(edge, x) : Mathf.Min(edge, x);
				}
			}
		}
		return edge;
	}

	public static ForegroundObstacle FindWall(Node context, bool left)
	{
		ForegroundObstacle best = null;
		foreach (Node node in context.GetTree().GetNodesInGroup("foreground"))
		{
			if (node is not ForegroundObstacle wall || wall.IsQueuedForDeletion() || !wall.IsSideWall ||
				(wall.GlobalPosition.X < 480f) != left)
				continue;
			// Spawn on an incoming wall, never suddenly next to the player.
			if (wall.GlobalPosition.Y < -64f && TryGetSpawnY(wall, out _) &&
				(best == null || wall.GlobalPosition.Y > best.GlobalPosition.Y))
				best = wall;
		}
		return best;
	}

	private static bool TryGetSpawnY(ForegroundObstacle wall, out float selected)
	{
		selected = 28f;
		float end = Mathf.Min(wall.GetChild<Sprite2D>(0).Texture.GetHeight() - 28f, -wall.GlobalPosition.Y - 64f);
		int available = 0;
		for (float y = 28f; y <= end; y += 128f)
		{
			bool clear = true;
			foreach (Node child in wall.GetChildren())
				if (child is Enemy enemy && !enemy.IsQueuedForDeletion() && Mathf.Abs(enemy.Position.Y - y) < 112f)
					clear = false;
			foreach (Node node in wall.GetTree().GetNodesInGroup("wall_crawlers"))
				if (node is Node2D other && !other.IsQueuedForDeletion() &&
					(other.GlobalPosition.X < 480f) == (wall.GlobalPosition.X < 480f) &&
					Mathf.Abs(other.GlobalPosition.Y - (wall.GlobalPosition.Y + y)) < 112f)
					clear = false;
			if (clear && GD.RandRange(0, available++) == 0)
				selected = y;
		}
		return available > 0;
	}
}
