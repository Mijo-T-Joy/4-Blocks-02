using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime BFS solver for 4 Blocks v2.
/// Calculates the next optimal move from any arbitrary block configuration in real time.
/// </summary>
public static class PuzzleSolver
{
    public static readonly Vector2Int[] Dirs =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public static readonly string[] DirNames = { "Up", "Down", "Left", "Right" };

    /// <summary>
    /// Simulates sliding all 4 blocks simultaneously in one direction.
    /// Blocks nearest to the wall in the slide direction are processed first.
    /// Preserves each block's index (0..3) in the returned array.
    /// </summary>
    public static Vector2Int[] SimulateSlide(Vector2Int[] blocks, Vector2Int dir, int width, int height, bool[,] wallGrid)
    {
        int count = blocks.Length;
        int[] order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;

        // Sort indices farthest along slide direction first
        Array.Sort(order, (a, b) =>
        {
            int projA = blocks[a].x * dir.x + blocks[a].y * dir.y;
            int projB = blocks[b].x * dir.x + blocks[b].y * dir.y;
            return projB.CompareTo(projA);
        });

        Vector2Int[] result = new Vector2Int[count];
        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();

        for (int i = 0; i < count; i++)
        {
            int idx = order[i];
            Vector2Int cur = blocks[idx];

            while (true)
            {
                Vector2Int next = cur + dir;
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= height) break;
                if (wallGrid != null && wallGrid[next.x, next.y]) break;
                if (occupied.Contains(next)) break;
                cur = next;
            }

            occupied.Add(cur);
            result[idx] = cur;
        }

        return result;
    }

    /// <summary>
    /// Encodes block positions into a canonical string key.
    /// </summary>
    public static string EncodeState(Vector2Int[] blocks, bool exactOrder)
    {
        if (exactOrder)
        {
            return $"{blocks[0].x},{blocks[0].y};{blocks[1].x},{blocks[1].y};{blocks[2].x},{blocks[2].y};{blocks[3].x},{blocks[3].y}";
        }

        int[] keys = new int[4];
        for (int i = 0; i < 4; i++) keys[i] = blocks[i].y * 64 + blocks[i].x;
        Array.Sort(keys);
        return $"{keys[0]};{keys[1]};{keys[2]};{keys[3]}";
    }

    /// <summary>
    /// Finds the single next optimal move direction from the current block positions towards the target positions.
    /// Returns Vector2Int.zero if already at targets or if no path is found.
    /// </summary>
    public static Vector2Int GetNextBestMove(
        Vector2Int[] currentBlocks,
        Vector2Int[] targetPositions,
        int width,
        int height,
        bool[,] wallGrid,
        bool exactOrder,
        int maxStates = 8000)
    {
        if (currentBlocks == null || currentBlocks.Length != 4 || targetPositions == null || targetPositions.Length != 4)
            return Vector2Int.zero;

        string startKey = EncodeState(currentBlocks, exactOrder);
        string targetKey = EncodeState(targetPositions, exactOrder);

        if (startKey == targetKey) return Vector2Int.zero;

        Dictionary<string, int> visited = new Dictionary<string, int>();
        Queue<StateStep> queue = new Queue<StateStep>();

        visited[startKey] = -1;

        // Step 1: Enqueue all 4 direct initial moves from current position
        for (int d = 0; d < 4; d++)
        {
            Vector2Int[] next = SimulateSlide(currentBlocks, Dirs[d], width, height, wallGrid);
            string nextKey = EncodeState(next, exactOrder);

            if (nextKey == startKey) continue; // Didn't move

            if (nextKey == targetKey)
            {
                return Dirs[d]; // 1-move win!
            }

            if (!visited.ContainsKey(nextKey))
            {
                visited[nextKey] = d;
                queue.Enqueue(new StateStep { Positions = next, FirstMoveIndex = d });
            }
        }

        // Step 2: BFS forward to find shortest path
        while (queue.Count > 0 && visited.Count < maxStates)
        {
            StateStep step = queue.Dequeue();

            for (int d = 0; d < 4; d++)
            {
                Vector2Int[] next = SimulateSlide(step.Positions, Dirs[d], width, height, wallGrid);
                string nextKey = EncodeState(next, exactOrder);

                if (nextKey == targetKey)
                {
                    return Dirs[step.FirstMoveIndex];
                }

                if (!visited.ContainsKey(nextKey))
                {
                    visited[nextKey] = step.FirstMoveIndex;
                    queue.Enqueue(new StateStep { Positions = next, FirstMoveIndex = step.FirstMoveIndex });
                }
            }
        }

        return Vector2Int.zero;
    }

    private struct StateStep
    {
        public Vector2Int[] Positions;
        public int FirstMoveIndex;
    }
}
