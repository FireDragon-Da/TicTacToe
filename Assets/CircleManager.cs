using System;
using Unity.Netcode;
using UnityEngine;

public class CircleManager : NetworkBehaviour
{
    [SerializeField] private GameObject winSquare;

    [SerializeField] private ClickableCircle[] circleArray;

    private bool winning = false;
    [SerializeField] private NetworkVariable<int> playerTurn = new NetworkVariable<int>(0);
    public int PlayerTurn => playerTurn.Value;
    public static CircleManager Instance;

    public override void OnNetworkSpawn()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        
    }

    void Update()
    {
        if (IsServer) ServerUpdate();
        if (IsClient) ClientUpdate();
    }

    void ServerUpdate()
    {
        winning = true;
        int numberToCheck = circleArray[0].CircleNumber;
        foreach (ClickableCircle circle in circleArray)
        {
            if (circle.CircleNumber != numberToCheck) winning = false;
        }

        ActivateWinSquareEveryoneRpc(winning);
    }

    void ClientUpdate()
    {

    }

    [Rpc(SendTo.Everyone)]
    private void ActivateWinSquareEveryoneRpc(bool active)
    {
        winSquare.SetActive(active);
    }

    public void EndTurn()
    {
        playerTurn.Value++;
        if(playerTurn.Value > 1) playerTurn.Value = 0;
    }

}
