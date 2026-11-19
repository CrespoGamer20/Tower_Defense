using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TowerPlacement : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GameObject towerPrefab;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || mainCamera == null)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector3 screen = mouse.position.ReadValue();
        screen.z = -mainCamera.transform.position.z;
        TryPlace(mainCamera.ScreenToWorldPoint(screen));
    }

    public bool TryPlace(Vector3 position)
    {
        if (towerPrefab == null || gridManager == null ||
            !gridManager.TryGetBuildableCell(position, out Vector3Int cell) ||
            !gridManager.TryOccupyCell(cell))
            return false;

        GameObject tower = Instantiate(towerPrefab, gridManager.GetCellCenter(cell), Quaternion.identity);
        if (tower.TryGetComponent(out HealthController health))
        {
            health.Died += () =>
            {
                gridManager.ReleaseCell(cell);
                Destroy(tower);
            };
        }
        return true;
    }
}
