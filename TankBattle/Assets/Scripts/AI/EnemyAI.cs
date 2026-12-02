using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using NUnit.Framework;

public class EnemyAI : MonoBehaviour
{
    private const float Is_In_Turret_Sight = 5;

    [SerializeField] private TankBehaviour MyTank;
    [SerializeField] private TankBehaviour TargetTank;

    private CancellationTokenSource _cts;

    public EnemySettings enemySettings;
    private NavMeshPath _currentPath;
    private int _currentPathIndex;

    [SerializeField] private LayerMask _obstacleLayers;

    private bool _isHaveObstacle = false;


    public void Initialize(TankBehaviour controllingTank, TankBehaviour targetTank)
    {
        MyTank = controllingTank;
        TargetTank = targetTank;
    }

    [ContextMenu("ActivateAI")]
    public void ActivateAI()
    {
        _cts?.Cancel();
        _cts?.Dispose();

        _cts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());

        CalculatePath(MyTank.transform.position, TargetTank.transform.position);
        ActivityAsync().Forget();
    }

    public void DeactivateAI()
    {
        MyTank.MoveTank(Vector2.zero);
        _cts.Cancel();
    }

    private async UniTask ActivityAsync()
    {
        while (!_cts.IsCancellationRequested)
        {

            if (MyTank == null)
                _cts.Cancel();

            _isHaveObstacle = HasObstacleBetweenTarget();

            GoToTheTarget();
            ShootingAI();

            await UniTask.Yield(PlayerLoopTiming.Update);
        }
    }

    #region  Movement

    public void GoToTheTarget()
    {
        if (MyTank == null || MyTank.transform == null)
            return;

        Vector3 myPosition = MyTank.transform.position;
        Vector3 targetPosition = TargetTank.transform.position;

        if (Vector3.Distance(myPosition, targetPosition) < enemySettings.StopMovingRange && _isHaveObstacle)
        {
            if (Vector3.Distance(myPosition, targetPosition) > enemySettings.RotatingRange &&
            !IsAimedAt(MyTank.transform, TargetTank.transform.position, 10))
            {
                FaceTarget(TargetTank.transform.position);
                return;
            }
            else
                MyTank.MoveTank(Vector2.zero);
            return;
        }



        if (_currentPath == null || _currentPath.corners[_currentPath.corners.Length - 1] != targetPosition)
            CalculatePath(myPosition, targetPosition);

        if (Vector3.Distance(myPosition, _currentPath.corners[_currentPathIndex]) < 1)
            _currentPathIndex++;

        if (Vector3.Distance(myPosition, targetPosition) > enemySettings.RotatingRange &&
        !IsAimedAt(MyTank.transform, _currentPath.corners[_currentPathIndex], 10))
        {
            FaceTarget(_currentPath.corners[_currentPathIndex]);
            return;
        }

        MyTank.MoveTank((_currentPath.corners[_currentPathIndex] - myPosition).normalized);
    }

    private void FaceTarget(Vector3 target)
    {
        MyTank.RotateTank(DirectionToTarget(target));
    }


    private void CalculatePath(Vector3 startPosition, Vector3 endPosition)
    {
        _currentPath = new NavMeshPath();
        _currentPathIndex = 0;

        NavMesh.CalculatePath(startPosition, endPosition, NavMesh.AllAreas, _currentPath);
    }
    #endregion

    #region Shooting

    public void ShootingAI()
    {
        if (MyTank == null || MyTank.transform == null)
            return;

        if (IsShotingRange())
        {
            MyTank.RotateTurret(DirectionToTarget(TargetTank.transform.position));

            foreach (var gun in MyTank.TankCannon)
            {
                if (IsAimedAt(gun.transform.parent, TargetTank.transform.position, Is_In_Turret_Sight) || _isHaveObstacle)
                    gun.TryShoot();
            }
        }
    }

    private bool IsShotingRange() => Vector3.Distance(MyTank.transform.position, TargetTank.transform.position) < enemySettings.ShootRange;

    public bool HasObstacleBetweenTarget()
    {
        Vector3 startPoint = MyTank.transform.position + Vector3.up * 0.5f;
        Vector3 endPoint = TargetTank.transform.position + Vector3.up * 0.5f;

        Vector3 direction = endPoint - startPoint;
        float distance = direction.magnitude;

        if (distance <= 0.001f)
            return false;

        direction /= distance;

        RaycastHit[] hits = Physics.RaycastAll(startPoint, direction, distance, _obstacleLayers, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            bool isMyCollider = false;

            foreach (var item in MyTank.HullArmor.armorStats)
            {
                if (hit.collider == item.Collider)
                {
                    isMyCollider = true;
                    break;
                }
            }

            if (isMyCollider || hit.collider == MyTank.HullArmor.PartCollider)
                continue;

            if (hit.collider == TargetTank.HullArmor.PartCollider)
                return false;

            foreach (var item in TargetTank.HullArmor.armorStats)
            {
                if (hit.collider == item.Collider)
                    return false;
            }

            //Debug.Log("hit collider info " + hit.collider.name);

            //if (hit.collider.transform.parent != null && hit.collider.transform.parent.parent != null)
            //    Debug.Log("hit collider info " + hit.collider.transform.parent.parent.name);


            return true;
        }

        return false;
    }

    private bool IsAimedAt(Transform gunTurret, Vector3 targetPoint, float maxAngle = 2f)
    {
        Vector3 directionToTarget = targetPoint - gunTurret.position;
        directionToTarget.y = 0f;

        if (directionToTarget.sqrMagnitude < 0.0001f)
            return true;

        Vector3 turretForward = gunTurret.forward;
        turretForward.y = 0f;

        float angle = Vector3.Angle(turretForward, directionToTarget);
        return angle < maxAngle;
    }

    private Vector3 DirectionToTarget(Vector3 target) => (target - MyTank.transform.position).normalized;



    #endregion

}

[System.Serializable]
public struct EnemySettings
{
    public float StopMovingRange;
    public float RotatingRange;

    public float ShootRange;

}