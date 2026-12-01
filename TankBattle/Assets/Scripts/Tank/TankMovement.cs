using UnityEngine;

public class TankMovement : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;

    private HullStats _hullStats;
    private float _currentSpeed;
    private Vector3 _currentMoveDirection;
    private Quaternion _targetRotation;
    private bool _isMoving;
    private bool _isRotatingMode;


    public void Initialize(HullStats hullStats)
    {
        _hullStats = hullStats;
    }

    private void Update()
    {
        // Збираємо введення в Update (щоб не пропустити натискання клавіш), 
        // але саму фізику та рух обробляємо у FixedUpdate
        if (_hullStats == null) return;

        _isMoving = Mathf.Abs(_currentMoveDirection.x) > 0.01f || Mathf.Abs(_currentMoveDirection.y) > 0.01f;

        if (_isRotatingMode)
        {

            Vector3 moveDirNorm = _currentMoveDirection.normalized;
            Vector3 inputDir3D = new Vector3(moveDirNorm.x, 0, moveDirNorm.y);

            Decelerate(_hullStats.Decceleration);
            
            _targetRotation = Quaternion.LookRotation(inputDir3D, Vector3.up);

        }
        else
        {

            if (_isMoving)
            {
                Vector3 moveDirNorm = _currentMoveDirection.normalized;
                Vector3 inputDir3D = new Vector3(moveDirNorm.x, 0, moveDirNorm.y);

                // Визначаємо, їдемо ми вперед чи назад відносно того, куди дивиться корпус
                bool isMovingForward = Vector3.Dot(transform.forward, inputDir3D) >= 0;

                if (isMovingForward)
                {
                    _currentSpeed += _hullStats.Acceleration * Time.deltaTime;
                    _targetRotation = Quaternion.LookRotation(inputDir3D, Vector3.up);
                }
                else
                {
                    // Задній хід (можна трохи зменшити прискорення або залишити стандартним)
                    _currentSpeed -= _hullStats.Acceleration * Time.deltaTime;
                    _targetRotation = Quaternion.LookRotation(-inputDir3D, Vector3.up);
                }
            }
            else
            {
                Decelerate(_hullStats.Decceleration);
            }
        }

        _isRotatingMode = false;

        // Суворо обмежуємо швидкість (від половинної швидкості назад до повної вперед)
        float maxSpeed = _hullStats.MaxSpeed;
        _currentSpeed = Mathf.Clamp(_currentSpeed, -maxSpeed * 0.5f, maxSpeed);
    }

    private void FixedUpdate()
    {
        if (_hullStats == null) return;

        // 1. Плавний поворот через Rigidbody
        Quaternion rotated = Quaternion.RotateTowards(
            _rb.rotation,
            _targetRotation,
            _hullStats.RotationSpeed * Time.fixedDeltaTime);
        _rb.MoveRotation(rotated);

        // 2. Фізичне переміщення через velocity (танки тепер не проїжджатимуть крізь інші колайдери)
        Vector3 velocity = transform.forward * _currentSpeed;
        velocity.y = _rb.linearVelocity.y; // Зберігаємо гравітацію
        _rb.linearVelocity = velocity;
    }

    public void SetMoveDirection(Vector3 direction)
    {
        _currentMoveDirection = direction;
    }


    public void SetRotateDirection(Vector3 direction)
    {
        _isRotatingMode = true;
        _currentMoveDirection = direction;

    }

    private void Decelerate(float decelerationRate)
    {
        if (_currentSpeed > 0f)
        {
            _currentSpeed -= decelerationRate * Time.deltaTime;
            if (_currentSpeed < 0f) _currentSpeed = 0f;
        }
        else if (_currentSpeed < 0f)
        {
            _currentSpeed += decelerationRate * Time.deltaTime;
            if (_currentSpeed > 0f) _currentSpeed = 0f;
        }
    }
}