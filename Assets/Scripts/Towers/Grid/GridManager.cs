
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    [Header("Configuracion del tablero")]
    [SerializeField] private Grid gameGrid;
    [SerializeField] private Tilemap buildableTiles;

    private HashSet<Vector3Int> occupiedCells =
        new HashSet<Vector3Int>();

    public void Configure(Grid grid, Tilemap tiles)
    {
        gameGrid = grid;
        buildableTiles = tiles;
    }

    public bool TryGetBuildableCell(
        Vector3 worldPosition,
        out Vector3Int cell)
    {
        cell = default;
        if (gameGrid == null || buildableTiles == null)
            return false;

        cell = gameGrid.WorldToCell(worldPosition);

        if (buildableTiles == null || !buildableTiles.HasTile(cell))
            return false;

        if (occupiedCells.Contains(cell))
            return false;

        return true;
    }

    public bool TryOccupyCell(Vector3Int cell)
    {
        if (buildableTiles == null || !buildableTiles.HasTile(cell))
            return false;

        return occupiedCells.Add(cell);
    }

    public void ReleaseCell(Vector3Int cell)
    {
        occupiedCells.Remove(cell);
    }

    public IEnumerable<Vector3Int> GetBuildableCells()
    {
        if (buildableTiles == null)
            yield break;

        foreach (Vector3Int cell in buildableTiles.cellBounds.allPositionsWithin)
            if (buildableTiles.HasTile(cell))
                yield return cell;
    }

    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying || gameGrid == null)
            return;

        Gizmos.color = new Color(0.92f, 0.83f, 0.57f);
        foreach (Vector3Int cell in GetBuildableCells())
            Gizmos.DrawWireCube(GetCellCenter(cell), Vector3.one * 0.62f);
    }

    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        return gameGrid.WorldToCell(worldPosition);
    }

    public Vector3 GetCellCenter(Vector3Int cell)
    {
        return gameGrid.GetCellCenterWorld(cell);
    }
}
