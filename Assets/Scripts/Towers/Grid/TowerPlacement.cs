
using UnityEngine;
using UnityEngine.EventSystems;

public class TowerPlacement : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;

    [Header("Torre para colocar")]
    [SerializeField] private GameObject towerPrefab;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        PlaceTower();
    }

    private void PlaceTower()
    {
        if (towerPrefab == null || gridManager == null)
            return;

        Vector3 mousePosition =
            mainCamera.ScreenToWorldPoint(Input.mousePosition);

        Vector3Int cell;

        if (!gridManager.TryGetBuildableCell(
            mousePosition, out cell))
            return;

        if (!gridManager.TryOccupyCell(cell))
            return;

        Vector3 position =
            gridManager.GetCellCenter(cell);

        Instantiate(towerPrefab, position, Quaternion.identity);
    }
}
