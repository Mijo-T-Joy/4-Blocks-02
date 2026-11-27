using System;
using UnityEngine;

/// <summary>
/// Controls a single puzzle block's sliding movement.
///
/// HOW SLIDING WORKS:
///   1. GameManager calls SetSlideTarget(destination, gridSystem)
///      → Block stores the target world position and movement direction
///   2. GameManager calls StartSliding()
///      → Block moves toward the target in FixedUpdate()
///      → As the block traverses each grid cell along the path, it triggers
///        the grid cell dot breathing animation below it.
///   3. When close enough, block snaps to exact grid position.
///   4. Block fires OnStopped event → GameManager counts it
///   5. When all 4 blocks fire OnStopped, GameManager checks win
/// </summary>
public class Block : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  INSPECTOR SETTINGS
    // ──────────────────────────────────────────────

    [Header("Movement")]
    [Tooltip("How fast the block slides toward its target (units per second)")]
    public float slideSpeed = 15f;

    [Tooltip("When block is this close to target, snap to exact position")]
    public float snapThreshold = 0.05f;

    // ──────────────────────────────────────────────
    //  PUBLIC PROPERTIES
    // ──────────────────────────────────────────────

    /// <summary>
    /// Index of this block (0-3). Set by LevelManager when spawning.
    /// Used to match block to its target position in LevelData.
    /// </summary>
    public int BlockIndex { get; set; }

    /// <summary>
    /// Returns true while the block is actively sliding toward a target.
    /// GameManager checks this to prevent new input during movement.
    /// </summary>
    public bool IsSliding { get; private set; }

    /// <summary>
    /// Returns true if SetSlideTarget() was called and the block has
    /// a destination that differs from its current position.
    /// </summary>
    public bool HasTarget { get; private set; }

    /// <summary>
    /// Current grid position (snapped). 
    /// This is in GRID coordinates (includes boundary wall offset).
    /// </summary>
    public Vector2Int GridPosition { get; private set; }

    // ──────────────────────────────────────────────
    //  EVENTS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Fired when this block finishes sliding and snaps to its grid cell.
    /// GameManager subscribes to this — when all 4 blocks fire OnStopped,
    /// it increments the move counter and checks win condition.
    /// </summary>
    public event Action OnStopped;

    // ──────────────────────────────────────────────
    //  PRIVATE STATE
    // ──────────────────────────────────────────────

    private Rigidbody2D rb;
    private Vector3 targetWorldPosition;
    private Vector2Int targetGridPosition;
    private GridSystem gridSystem;

    // Slide tracking for path dot triggers
    private Vector2Int slideDirNormalized;
    private Vector2Int lastTriggeredGridPos = new Vector2Int(-1, -1);

    // ──────────────────────────────────────────────
    //  UNITY LIFECYCLE
    // ──────────────────────────────────────────────

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// FixedUpdate is used because we're moving via Rigidbody2D.MovePosition().
    /// Physics operations should always happen in FixedUpdate for consistency.
    /// </summary>
    void FixedUpdate()
    {
        if (!IsSliding) return;

        // Move toward target
        Vector3 currentPos = rb.position;
        Vector3 newPos = Vector3.MoveTowards(currentPos, targetWorldPosition,
                                              slideSpeed * Time.fixedDeltaTime);
        rb.MovePosition(newPos);

        // Movement path: trigger grid cell dots as block traverses over them
        UpdatePathDotAnimations(newPos);

        // Check if we've arrived
        float distance = Vector3.Distance(newPos, targetWorldPosition);
        if (distance <= snapThreshold)
        {
            // Snap to exact grid position
            rb.MovePosition(targetWorldPosition);
            GridPosition = targetGridPosition;
            IsSliding = false;
            HasTarget = false;

            // Ensure destination cell dot is triggered
            if (lastTriggeredGridPos != targetGridPosition && LevelManager.Instance != null)
            {
                LevelManager.Instance.AnimateCellDot(targetGridPosition);
                lastTriggeredGridPos = targetGridPosition;
            }

            // Notify GameManager that this block has stopped
            OnStopped?.Invoke();
        }
    }

    // ──────────────────────────────────────────────
    //  PATH DOT TRIGGER HELPERS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Checks which grid cells the block enters and triggers their breathing dot animation.
    /// Handles multi-cell hops per frame so no dots along the path are ever skipped.
    /// </summary>
    private void UpdatePathDotAnimations(Vector3 currentWorldPos)
    {
        if (gridSystem == null || LevelManager.Instance == null) return;

        Vector2Int currentCell = gridSystem.WorldToGrid(currentWorldPos);
        if (currentCell != lastTriggeredGridPos)
        {
            if (slideDirNormalized != Vector2Int.zero && lastTriggeredGridPos.x >= 0 && lastTriggeredGridPos.y >= 0)
            {
                Vector2Int step = lastTriggeredGridPos;
                // Step through any intervening cells in case of high frame velocity
                while (step != currentCell)
                {
                    step += slideDirNormalized;
                    LevelManager.Instance.AnimateCellDot(step);
                    if (step == currentCell) break;
                }
            }
            else
            {
                LevelManager.Instance.AnimateCellDot(currentCell);
            }

            lastTriggeredGridPos = currentCell;
        }
    }

    // ──────────────────────────────────────────────
    //  PUBLIC METHODS (called by GameManager)
    // ──────────────────────────────────────────────

    /// <summary>
    /// Sets where this block should slide to.
    /// Called by GameManager BEFORE StartSliding().
    /// </summary>
    public void SetSlideTarget(Vector2Int gridDestination, GridSystem gridSystem)
    {
        this.gridSystem = gridSystem;
        Vector3 worldDest = gridSystem.GridToWorld(gridDestination);

        if (Vector3.Distance(transform.position, worldDest) < snapThreshold)
        {
            // Already at destination — no need to slide
            HasTarget = false;
            slideDirNormalized = Vector2Int.zero;
            return;
        }

        targetGridPosition = gridDestination;
        targetWorldPosition = worldDest;
        HasTarget = true;

        int dirX = Math.Sign(targetGridPosition.x - GridPosition.x);
        int dirY = Math.Sign(targetGridPosition.y - GridPosition.y);
        slideDirNormalized = new Vector2Int(dirX, dirY);
    }

    /// <summary>
    /// Begins the sliding animation toward the target set by SetSlideTarget().
    /// The actual movement happens in FixedUpdate().
    /// </summary>
    public void StartSliding()
    {
        if (!HasTarget) return;

        IsSliding = true;
        lastTriggeredGridPos = GridPosition;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySlideSound();
        }
    }

    /// <summary>
    /// Instantly moves the block to a grid position without animation.
    /// Used for:
    ///   - Initial spawning (LevelManager places blocks)
    ///   - Undo (GameManager restores previous positions)
    ///   - Restart (reload the level)
    /// </summary>
    public void TeleportToGrid(Vector2Int gridPosition, GridSystem gridSystem)
    {
        this.gridSystem = gridSystem;
        GridPosition = gridPosition;
        targetGridPosition = gridPosition;
        slideDirNormalized = Vector2Int.zero;
        lastTriggeredGridPos = gridPosition;

        Vector3 worldPos = gridSystem.GridToWorld(gridPosition);
        transform.position = worldPos;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = worldPos;
        IsSliding = false;
        HasTarget = false;
    }

    /// <summary>
    /// Snaps the block to the nearest grid cell center.
    /// </summary>
    public void SnapToGrid()
    {
        // Safety method
    }
}
