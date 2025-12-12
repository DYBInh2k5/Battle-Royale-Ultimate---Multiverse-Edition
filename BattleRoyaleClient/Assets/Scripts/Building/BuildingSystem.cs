using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace BattleRoyale.Building
{
    public class BuildingSystem : NetworkBehaviour
    {
        [Header("Building Settings")]
        public BuildingPiece[] buildingPieces;
        public LayerMask buildableLayer = -1;
        public LayerMask obstacleLayer = -1;
        public float buildRange = 5f;
        public float buildTime = 2f;
        
        [Header("Materials")]
        public int wood = 0;
        public int stone = 0;
        public int metal = 0;
        
        [Header("UI")]
        public GameObject buildingUI;
        public Transform previewParent;
        
        private bool isBuildingMode = false;
        private int selectedPieceIndex = 0;
        private GameObject currentPreview;
        private Camera playerCamera;
        private PlayerController playerController;
        
        // Network sync
        private readonly SyncList<BuildingData> buildings = new SyncList<BuildingData>();
        
        void Start()
        {
            playerCamera = Camera.main;
            playerController = GetComponent<PlayerController>();
            
            buildings.Callback += OnBuildingsChanged;
        }
        
        void Update()
        {
            if (!isLocalPlayer) return;
            
            HandleBuildingInput();
            
            if (isBuildingMode)
            {
                UpdateBuildingPreview();
            }
        }
        
        void HandleBuildingInput()
        {
            // Toggle building mode
            if (Input.GetKeyDown(KeyCode.B))
            {
                ToggleBuildingMode();
            }
            
            if (!isBuildingMode) return;
            
            // Select building pieces
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectBuildingPiece(0); // Wall
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectBuildingPiece(1); // Floor
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectBuildingPiece(2); // Stairs
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectBuildingPiece(3); // Roof
            
            // Rotate building piece
            if (Input.GetKeyDown(KeyCode.R))
            {
                RotateBuildingPiece();
            }
            
            // Place building
            if (Input.GetMouseButtonDown(0))
            {
                TryPlaceBuilding();
            }
            
            // Cancel building
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleBuildingMode();
            }
        }
        
        void ToggleBuildingMode()
        {
            isBuildingMode = !isBuildingMode;
            
            if (buildingUI != null)
            {
                buildingUI.SetActive(isBuildingMode);
            }
            
            if (isBuildingMode)
            {
                CreatePreview();
            }
            else
            {
                DestroyPreview();
            }
            
            // Disable weapon system while building
            var weaponSystem = GetComponent<WeaponSystem>();
            if (weaponSystem != null)
            {
                weaponSystem.enabled = !isBuildingMode;
            }
        }
        
        void SelectBuildingPiece(int index)
        {
            if (index >= 0 && index < buildingPieces.Length)
            {
                selectedPieceIndex = index;
                CreatePreview();
            }
        }
        
        void CreatePreview()
        {
            DestroyPreview();
            
            if (selectedPieceIndex < buildingPieces.Length)
            {
                var piece = buildingPieces[selectedPieceIndex];
                currentPreview = Instantiate(piece.previewPrefab, previewParent);
                
                // Make preview transparent
                MakePreviewTransparent(currentPreview);
            }
        }
        
        void DestroyPreview()
        {
            if (currentPreview != null)
            {
                Destroy(currentPreview);
                currentPreview = null;
            }
        }
        
        void UpdateBuildingPreview()
        {
            if (currentPreview == null) return;
            
            // Raycast to find build position
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
            
            if (Physics.Raycast(ray, out RaycastHit hit, buildRange, buildableLayer))
            {
                Vector3 buildPos = SnapToGrid(hit.point);
                currentPreview.transform.position = buildPos;
                
                // Check if position is valid
                bool canBuild = CanBuildAtPosition(buildPos, selectedPieceIndex);
                SetPreviewColor(canBuild);
            }
        }
        
        Vector3 SnapToGrid(Vector3 position)
        {
            float gridSize = 2f; // 2 meter grid
            
            float snappedX = Mathf.Round(position.x / gridSize) * gridSize;
            float snappedZ = Mathf.Round(position.z / gridSize) * gridSize;
            
            return new Vector3(snappedX, position.y, snappedZ);
        }
        
        bool CanBuildAtPosition(Vector3 position, int pieceIndex)
        {
            var piece = buildingPieces[pieceIndex];
            
            // Check for obstacles
            Bounds bounds = new Bounds(position, piece.size);
            Collider[] obstacles = Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity, obstacleLayer);
            
            if (obstacles.Length > 0) return false;
            
            // Check material requirements
            if (wood < piece.woodCost || stone < piece.stoneCost || metal < piece.metalCost)
            {
                return false;
            }
            
            // Check for existing buildings
            foreach (var building in buildings)
            {
                if (Vector3.Distance(building.position, position) < 1f)
                {
                    return false;
                }
            }
            
            return true;
        }
        
        void TryPlaceBuilding()
        {
            if (currentPreview == null) return;
            
            Vector3 buildPos = currentPreview.transform.position;
            Quaternion buildRot = currentPreview.transform.rotation;
            
            if (CanBuildAtPosition(buildPos, selectedPieceIndex))
            {
                CmdPlaceBuilding(buildPos, buildRot, selectedPieceIndex);
            }
        }
        
        [Command]
        void CmdPlaceBuilding(Vector3 position, Quaternion rotation, int pieceIndex)
        {
            var piece = buildingPieces[pieceIndex];
            
            // Deduct materials
            wood -= piece.woodCost;
            stone -= piece.stoneCost;
            metal -= piece.metalCost;
            
            // Create building data
            BuildingData buildingData = new BuildingData
            {
                id = System.Guid.NewGuid().ToString(),
                position = position,
                rotation = rotation,
                pieceIndex = pieceIndex,
                health = piece.maxHealth,
                ownerId = netId
            };
            
            buildings.Add(buildingData);
            
            // Spawn building object
            GameObject buildingObj = Instantiate(piece.buildingPrefab, position, rotation);
            NetworkServer.Spawn(buildingObj);
            
            var buildingComponent = buildingObj.GetComponent<Building>();
            if (buildingComponent != null)
            {
                buildingComponent.Initialize(buildingData);
            }
        }
        
        void RotateBuildingPiece()
        {
            if (currentPreview != null)
            {
                currentPreview.transform.Rotate(0, 90f, 0);
            }
        }
        
        void MakePreviewTransparent(GameObject obj)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            
            foreach (var renderer in renderers)
            {
                foreach (var material in renderer.materials)
                {
                    // Make material transparent
                    material.color = new Color(material.color.r, material.color.g, material.color.b, 0.5f);
                }
            }
        }
        
        void SetPreviewColor(bool canBuild)
        {
            if (currentPreview == null) return;
            
            Color color = canBuild ? Color.green : Color.red;
            color.a = 0.5f;
            
            Renderer[] renderers = currentPreview.GetComponentsInChildren<Renderer>();
            
            foreach (var renderer in renderers)
            {
                foreach (var material in renderer.materials)
                {
                    material.color = color;
                }
            }
        }
        
        void OnBuildingsChanged(SyncList<BuildingData>.Operation op, int index, BuildingData oldBuilding, BuildingData newBuilding)
        {
            // Update UI or handle building changes
        }
        
        [Server]
        public void AddMaterials(MaterialType type, int amount)
        {
            switch (type)
            {
                case MaterialType.Wood:
                    wood += amount;
                    break;
                case MaterialType.Stone:
                    stone += amount;
                    break;
                case MaterialType.Metal:
                    metal += amount;
                    break;
            }
            
            RpcUpdateMaterials(wood, stone, metal);
        }
        
        [ClientRpc]
        void RpcUpdateMaterials(int w, int s, int m)
        {
            wood = w;
            stone = s;
            metal = m;
            
            // Update UI
            UIManager.Instance?.UpdateMaterials(wood, stone, metal);
        }
        
        public void DestroyBuilding(string buildingId)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].id == buildingId)
                {
                    buildings.RemoveAt(i);
                    break;
                }
            }
        }
    }
    
    [System.Serializable]
    public class BuildingPiece
    {
        public string name;
        public GameObject buildingPrefab;
        public GameObject previewPrefab;
        public Vector3 size = Vector3.one;
        public float maxHealth = 100f;
        
        [Header("Material Costs")]
        public int woodCost = 10;
        public int stoneCost = 0;
        public int metalCost = 0;
        
        public BuildingType type;
    }
    
    [System.Serializable]
    public struct BuildingData
    {
        public string id;
        public Vector3 position;
        public Quaternion rotation;
        public int pieceIndex;
        public float health;
        public uint ownerId;
    }
    
    public enum BuildingType
    {
        Wall,
        Floor,
        Stairs,
        Roof,
        Door,
        Window
    }
    
    public enum MaterialType
    {
        Wood,
        Stone,
        Metal
    }
}