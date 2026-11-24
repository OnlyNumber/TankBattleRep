using System;
using Cysharp.Threading.Tasks;
using Unity.Cinemachine;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private EnemySpawner _enemySpawner;
    [SerializeField] private RewardGiver _rewardGiver;
    [SerializeField] private ButtonWindow _completeWaveWindow;
    [SerializeField] private ButtonWindow _loseWaveWindow;


    [SerializeField] private PlayerUI _playerUI;
    [SerializeField] private PlayerInput _playerInput;
    [SerializeField] private PlayerTank _playerTankControlling;
    [SerializeField] private CinemachineCamera _camera;

    [SerializeField] private TankBehaviour _baseTankBehaviour;
    [SerializeField] private GunReloadIndicator _gunReloadIndicatorPrefab;

    public bool SpawnWaves = true;


    void Start()
    {
        PlayerInstance.Instance.OnDataLoaded += Initialize;

        _completeWaveWindow.Button.onClick.AddListener(LoadHangar);
        _loseWaveWindow.Button.onClick.AddListener(LoadMainMenu);


    }

    private void Initialize()
    {
        var playerTank = CreatePlayer();

        playerTank.Initialize();
        _playerTankControlling.Initialize(playerTank, _playerInput, PlayerDeath);
        _playerUI.Initialize(playerTank, _enemySpawner);

        foreach (var turret in playerTank.TankTurrets)
        {
            foreach (var cannon in TankBehaviour.FindParts<Gun>(turret.PartContainer.GunPlace))
            {
                var reloadIndicator = Instantiate(_gunReloadIndicatorPrefab);
                reloadIndicator.Initialize(cannon);
                reloadIndicator.transform.SetParent(cannon.transform);
                reloadIndicator.transform.localPosition = new Vector3(0, 0.5f, 0);

                turret.OnTurretRotationComplete += cannon.TryShoot;
            }
        }

        _camera.Follow = playerTank.transform;

        _enemySpawner.Initialize(playerTank);
        _enemySpawner.OnDeathSpawnedUnit += _rewardGiver.GetRewardForEnemy;
        _enemySpawner.OnEndWaves += () => _rewardGiver.RewardMessage(playerTank.transform.position, 200);
        _enemySpawner.OnEndWaves += _completeWaveWindow.Show;

        if (SpawnWaves)
            _enemySpawner.ActivateWaves();
    }

    private TankBehaviour CreatePlayer()
    {
        //Change to creation from parts later
        var mainHull = TankCreator.PartSaveToTankParts(PlayerInstance.Instance.PlayerData.CurrentTank);
        var tankBehaviour = ControllerGameObjectPooler.GetFromPrefab(_baseTankBehaviour) as TankBehaviour;//.GameObject.GetComponent<TankBehaviour>();

        mainHull.GameObject.transform.SetParent(tankBehaviour.transform);
        mainHull.GameObject.transform.localPosition = Vector3.zero;

        tankBehaviour.SetUpParts(mainHull);

        return tankBehaviour;
    }

    private void PlayerDeath(TankBehaviour tankBehaviour)
    {
        _enemySpawner.DeactivateAI();
        _loseWaveWindow.Show();
    }

    private void LoadHangar()
    {
        ControllerGameObjectPooler.ClearPools();
        PlayerInstance.Instance.Save();
        SceneController.LoadScene(SceneIndex.Hangar);
    }

    private void LoadMainMenu()
    {
        ControllerGameObjectPooler.ClearPools();
        PlayerInstance.Instance.SaveNothing();
        SceneController.LoadScene(SceneIndex.MainMenu);
    }
}
