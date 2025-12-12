using UnityEngine;
using UnityEngine.AI;
using Mirror;
using System.Collections;
using System.Collections.Generic;

namespace BattleRoyale.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class AIBot : NetworkBehaviour
    {
        [Header("AI Settings")]
        public float detectionRange = 50f;
        public float attackRange = 30f;
        public float hearingRange = 25f;
        public float fieldOfView = 120f;
        
        [Header("Combat")]
        public float shootAccuracy = 0.7f;
        public float reactionTime = 0.5f;
        public float burstFireDuration = 2f;
        public float burstCooldown = 1f;
        
        [Header("Movement")]
        public float patrolRadius = 20f;
        public float wanderSpeed = 2f;
        public float chaseSpeed = 5f;
        public float retreatDistance = 10f;
        
        [Header("Loot Behavior")]
        public float lootSearchRadius = 15f;
        public float lootPriority = 0.3f;
        
        private NavMeshAgent agent;
        private PlayerController playerController;
        private WeaponSystem weaponSystem;
        private InventorySystem inventory;
        
        // AI State
        private AIState currentState = AIState.Patrol;
        private Transform currentTarget;
        private Vector3 patrolCenter;
        private Vector3 currentDestination;
        private float lastShotTime;
        private float lastStateChange;
        
        // Combat
        private bool isInCombat = false;
        private float combatTimer = 0f;
        private List<Transform> knownEnemies = new List<Transform>();
        
        // Pathfinding
        private Vector3 lastKnownEnemyPosition;
        private float searchTimer = 0f;
        
        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            playerController = GetComponent<PlayerController>();
            weaponSystem = GetComponent<WeaponSystem>();
            inventory = GetComponent<InventorySystem>();
            
            patrolCenter = transform.position;
            
            if (isServer)
            {
                StartCoroutine(AIUpdateLoop());
                StartCoroutine(PerceptionUpdate());
            }
        }
        
        IEnumerator AIUpdateLoop()
        {
            while (playerController.isAlive)
            {
                UpdateAI();
                yield return new WaitForSeconds(0.1f); // 10 FPS AI updates
            }
        }
        
        IEnumerator PerceptionUpdate()
        {
            while (playerController.isAlive)
            {
                UpdatePerception();
                yield return new WaitForSeconds(0.2f); // 5 FPS perception
            }
        }
        
        void UpdateAI()
        {
            if (!isServer) return;
            
            switch (currentState)
            {
                case AIState.Patrol:
                    UpdatePatrol();
                    break;
                case AIState.Investigate:
                    UpdateInvestigate();
                    break;
                case AIState.Combat:
                    UpdateCombat();
                    break;
                case AIState.Retreat:
                    UpdateRetreat();
                    break;
                case AIState.Loot:
                    UpdateLoot();
                    break;
                case AIState.MovingToSafeZone:
                    UpdateMoveToSafeZone();
                    break;
            }
            
            // Check safe zone
            CheckSafeZone();
        }
        
        void UpdatePerception()
        {
            if (!isServer) return;
            
            // Find nearby players
            Collider[] nearbyObjects = Physics.OverlapSphere(transform.position, detectionRange);
            
            foreach (var obj in nearbyObjects)
            {
                var enemy = obj.GetComponent<PlayerController>();
                if (enemy != null && enemy != playerController && enemy.isAlive)
                {
                    if (CanSeeTarget(enemy.transform))
                    {
                        OnEnemySpotted(enemy.transform);
                    }
                }
                
                // Check for gunfire sounds
                var weaponSystem = obj.GetComponent<WeaponSystem>();
                if (weaponSystem != null && Vector3.Distance(transform.position, obj.transform.position) <= hearingRange)
                {
                    OnSoundHeard(obj.transform.position);
                }
            }
            
            // Remove dead or distant enemies
            knownEnemies.RemoveAll(enemy => 
                enemy == null || 
                !enemy.GetComponent<PlayerController>().isAlive ||
                Vector3.Distance(transform.position, enemy.position) > detectionRange * 2f
            );
        }
        
        bool CanSeeTarget(Transform target)
        {
            Vector3 directionToTarget = (target.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, directionToTarget);
            
            if (angle > fieldOfView / 2f) return false;
            
            // Raycast to check line of sight
            if (Physics.Raycast(transform.position + Vector3.up, directionToTarget, out RaycastHit hit, detectionRange))
            {
                return hit.transform == target;
            }
            
            return false;
        }
        
        void OnEnemySpotted(Transform enemy)
        {
            if (!knownEnemies.Contains(enemy))
            {
                knownEnemies.Add(enemy);
            }
            
            currentTarget = enemy;
            lastKnownEnemyPosition = enemy.position;
            
            if (currentState != AIState.Combat)
            {
                ChangeState(AIState.Combat);
            }
        }
        
        void OnSoundHeard(Vector3 soundPosition)
        {
            if (currentState == AIState.Patrol)
            {
                currentDestination = soundPosition;
                ChangeState(AIState.Investigate);
            }
        }
        
        void UpdatePatrol()
        {
            agent.speed = wanderSpeed;
            
            // Check if reached destination or need new one
            if (!agent.hasPath || agent.remainingDistance < 2f)
            {
                Vector3 randomDirection = Random.insideUnitSphere * patrolRadius;
                randomDirection += patrolCenter;
                
                if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
                {
                    currentDestination = hit.position;
                    agent.SetDestination(currentDestination);
                }
            }
            
            // Look for loot occasionally
            if (Random.Range(0f, 1f) < lootPriority * Time.deltaTime)
            {
                if (FindNearbyLoot())
                {
                    ChangeState(AIState.Loot);
                }
            }
        }
        
        void UpdateInvestigate()
        {
            agent.speed = chaseSpeed * 0.7f;
            
            if (!agent.hasPath)
            {
                agent.SetDestination(currentDestination);
            }
            
            // Return to patrol after investigating
            if (agent.remainingDistance < 2f)
            {
                searchTimer += Time.deltaTime;
                if (searchTimer > 5f)
                {
                    searchTimer = 0f;
                    ChangeState(AIState.Patrol);
                }
            }
        }
        
        void UpdateCombat()
        {
            if (currentTarget == null || !currentTarget.GetComponent<PlayerController>().isAlive)
            {
                // Find new target
                currentTarget = FindNearestEnemy();
                if (currentTarget == null)
                {
                    ChangeState(AIState.Patrol);
                    return;
                }
            }
            
            float distanceToTarget = Vector3.Distance(transform.position, currentTarget.position);
            
            // Move towards or away from target
            if (distanceToTarget > attackRange)
            {
                // Chase target
                agent.speed = chaseSpeed;
                agent.SetDestination(currentTarget.position);
            }
            else if (distanceToTarget < retreatDistance)
            {
                // Retreat to optimal range
                Vector3 retreatDirection = (transform.position - currentTarget.position).normalized;
                Vector3 retreatPosition = transform.position + retreatDirection * retreatDistance;
                
                if (NavMesh.SamplePosition(retreatPosition, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                }
            }
            else
            {
                // In optimal range, stop and shoot
                agent.ResetPath();
                
                // Look at target
                Vector3 lookDirection = (currentTarget.position - transform.position).normalized;
                transform.rotation = Quaternion.LookRotation(lookDirection);
                
                // Shoot at target
                TryShootAtTarget();
            }
            
            // Check if should retreat (low health)
            if (playerController.health < 30f)
            {
                ChangeState(AIState.Retreat);
            }
        }
        
        void UpdateRetreat()
        {
            agent.speed = chaseSpeed;
            
            // Find cover or health items
            Vector3 retreatDirection = currentTarget != null ? 
                (transform.position - currentTarget.position).normalized : 
                Random.insideUnitSphere;
                
            Vector3 retreatPosition = transform.position + retreatDirection * 20f;
            
            if (NavMesh.SamplePosition(retreatPosition, out NavMeshHit hit, 20f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
            
            // Return to combat when health is better
            if (playerController.health > 60f)
            {
                ChangeState(AIState.Combat);
            }
        }
        
        void UpdateLoot()
        {
            // Move to loot location
            if (agent.remainingDistance < 2f)
            {
                // Try to pick up loot
                Collider[] lootItems = Physics.OverlapSphere(transform.position, 3f);
                
                foreach (var item in lootItems)
                {
                    var lootItem = item.GetComponent<LootItem>();
                    if (lootItem != null)
                    {
                        lootItem.TryPickup(playerController);
                        break;
                    }
                }
                
                ChangeState(AIState.Patrol);
            }
        }
        
        void UpdateMoveToSafeZone()
        {
            agent.speed = chaseSpeed;
            
            // Move towards safe zone center
            if (GameManager.Instance != null)
            {
                Vector3 safeZoneCenter = GameManager.Instance.safeZoneCenter.position;
                agent.SetDestination(safeZoneCenter);
                
                // Check if in safe zone
                float distanceToCenter = Vector3.Distance(transform.position, safeZoneCenter);
                if (distanceToCenter <= GameManager.Instance.currentSafeZoneRadius)
                {
                    ChangeState(AIState.Patrol);
                }
            }
        }
        
        void TryShootAtTarget()
        {
            if (weaponSystem == null || currentTarget == null) return;
            
            if (Time.time - lastShotTime < (1f / weaponSystem.currentWeapon.fireRate) * 60f) return;
            
            // Add some inaccuracy
            Vector3 targetPosition = currentTarget.position + Vector3.up * 1.5f; // Aim at chest height
            Vector3 aimDirection = (targetPosition - transform.position).normalized;
            
            // Add inaccuracy based on AI skill
            float inaccuracy = (1f - shootAccuracy) * 2f;
            aimDirection += Random.insideUnitSphere * inaccuracy;
            
            // Simulate shooting
            if (Physics.Raycast(transform.position + Vector3.up, aimDirection, out RaycastHit hit, attackRange))
            {
                var hitPlayer = hit.collider.GetComponent<PlayerController>();
                if (hitPlayer != null && hitPlayer == currentTarget.GetComponent<PlayerController>())
                {
                    hitPlayer.TakeDamage(weaponSystem.currentWeapon.damage);
                }
            }
            
            lastShotTime = Time.time;
            
            // Play shoot effects
            RpcPlayShootEffects();
        }
        
        [ClientRpc]
        void RpcPlayShootEffects()
        {
            // Play muzzle flash and sound effects
            if (weaponSystem != null)
            {
                // Trigger weapon effects
            }
        }
        
        Transform FindNearestEnemy()
        {
            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            
            foreach (var enemy in knownEnemies)
            {
                if (enemy != null)
                {
                    float distance = Vector3.Distance(transform.position, enemy.position);
                    if (distance < nearestDistance)
                    {
                        nearest = enemy;
                        nearestDistance = distance;
                    }
                }
            }
            
            return nearest;
        }
        
        bool FindNearbyLoot()
        {
            Collider[] lootItems = Physics.OverlapSphere(transform.position, lootSearchRadius);
            
            foreach (var item in lootItems)
            {
                var lootItem = item.GetComponent<LootItem>();
                if (lootItem != null)
                {
                    currentDestination = item.transform.position;
                    agent.SetDestination(currentDestination);
                    return true;
                }
            }
            
            return false;
        }
        
        void CheckSafeZone()
        {
            if (GameManager.Instance == null) return;
            
            Vector3 safeZoneCenter = GameManager.Instance.safeZoneCenter.position;
            float distanceToCenter = Vector3.Distance(transform.position, safeZoneCenter);
            
            if (distanceToCenter > GameManager.Instance.currentSafeZoneRadius)
            {
                // Outside safe zone, prioritize getting in
                if (currentState != AIState.MovingToSafeZone)
                {
                    ChangeState(AIState.MovingToSafeZone);
                }
            }
        }
        
        void ChangeState(AIState newState)
        {
            currentState = newState;
            lastStateChange = Time.time;
            
            // State-specific initialization
            switch (newState)
            {
                case AIState.Combat:
                    isInCombat = true;
                    combatTimer = 0f;
                    break;
                case AIState.Patrol:
                    isInCombat = false;
                    currentTarget = null;
                    break;
            }
        }
        
        void OnDrawGizmosSelected()
        {
            // Draw detection range
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            
            // Draw attack range
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            
            // Draw patrol area
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(patrolCenter, patrolRadius);
        }
    }
    
    public enum AIState
    {
        Patrol,
        Investigate,
        Combat,
        Retreat,
        Loot,
        MovingToSafeZone
    }
}