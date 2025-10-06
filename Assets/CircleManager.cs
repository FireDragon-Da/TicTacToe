using System;
using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;

public class CircleManager : NetworkBehaviour
{
    [SerializeField] private GameObject winSquare;
    [SerializeField] private ClickableCircle[] circleArray;
    [SerializeField] private int maxPlayers = 4;
    
    // Network variables
    private NetworkVariable<int> currentPlayerTurn = new NetworkVariable<int>(0);
    private NetworkVariable<int> gameState = new NetworkVariable<int>(0); // 0 = playing, 1 = X wins, 2 = O wins, 3 = draw
    private NetworkVariable<int> playerCount = new NetworkVariable<int>(0);
    
    // Player marks: 1 = X, 2 = O, 3 = Triangle, 4 = Square (for 4 players)
    private Dictionary<ulong, int> playerMarks = new Dictionary<ulong, int>();
    
    public static CircleManager Instance;
    public int PlayerTurn => currentPlayerTurn.Value;
    public int GameState => gameState.Value;
    public int PlayerCount => playerCount.Value;

    public override void OnNetworkSpawn()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        
        // Subscribe to network events
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        
        if (IsServer)
        {
            // Initialize game
            InitializeGame();
        }
    }
    
    private void InitializeGame()
    {
        gameState.Value = 0;
        currentPlayerTurn.Value = 0; // Start with Player 1 (Client 0) as usual
        playerCount.Value = 0;
        
        // Reset all tiles
        if (circleArray != null)
        {
            foreach (var tile in circleArray)
            {
                if (tile != null)
                    tile.ResetTile();
            }
        }
        
        // Debug.Log($"Initialized game with {circleArray?.Length ?? 0} tiles");
    }
    
    private void OnClientConnected(ulong clientId)
    {
        if (IsServer)
        {
            playerCount.Value++;
            
            // Assign player mark
            int mark = playerCount.Value;
            playerMarks[clientId] = mark;
            
            Debug.Log($"*** PLAYER {clientId} JOINED SERVER - ASSIGNED MARK {mark} ***");
        }
    }
    
    private void OnClientDisconnected(ulong clientId)
    {
        if (IsServer)
        {
            playerCount.Value--;
            playerMarks.Remove(clientId);
            
            // Debug.Log($"Player {clientId} disconnected");
        }
    }
    
    public bool IsCurrentPlayerTurn()
    {
        if (!NetworkManager.Singleton.IsConnectedClient) 
        {
            Debug.Log("Not connected to network");
            return false;
        }
        
        ulong localClientId = NetworkManager.Singleton.LocalClientId;
        
        // Simple approach: use client ID to determine turn order
        // Client 0 = Player 1, Client 1 = Player 2, etc.
        int myPlayerNumber = (int)(localClientId % 1000000) + 1; // Convert client ID to player number
        int currentPlayerNumber = currentPlayerTurn.Value + 1;
        bool isCurrentTurn = myPlayerNumber == currentPlayerNumber;
        
        // Debug.Log($"*** TURN CHECK: Client {localClientId} - My player number: {myPlayerNumber}, Current turn: {currentPlayerNumber}, Is current turn: {isCurrentTurn} ***");
        
        return isCurrentTurn;
    }
    
    public int GetCurrentPlayerMark()
    {
        if (!NetworkManager.Singleton.IsConnectedClient) 
        {
            Debug.Log("GetCurrentPlayerMark: Not connected to network");
            return 0;
        }
        
        ulong localClientId = NetworkManager.Singleton.LocalClientId;
        
        // Simple approach: use client ID to determine player mark
        // Client 0 = Player 1 (mark 1), Client 1 = Player 2 (mark 2), etc.
        int playerMark = (int)(localClientId % 1000000) + 1;
        
        // Debug.Log($"*** GetCurrentPlayerMark: Client {localClientId} gets mark {playerMark} ***");
        
        return playerMark;
    }

    void Update()
    {
        if (IsServer) ServerUpdate();
        if (IsClient) ClientUpdate();
    }

    void ServerUpdate()
    {
        // Check for win condition
        CheckWinCondition();
    }

    void ClientUpdate()
    {
        // Update win square visibility
        if (winSquare != null)
        {
            winSquare.SetActive(gameState.Value > 0);
        }
    }
    
    private void CheckWinCondition()
    {
        if (!IsServer) return;
        
        // Only check win condition if we have exactly 9 tiles (3x3 grid)
        if (circleArray == null || circleArray.Length != 9)
        {
            Debug.LogWarning($"CircleArray length is {circleArray?.Length ?? 0}, expected 9 for TicTacToe. Skipping win check.");
            return;
        }
        
        // Check all possible winning combinations for 3x3 TicTacToe
        int[][] winningCombinations = {
            new int[] {0, 1, 2}, // Top row
            new int[] {3, 4, 5}, // Middle row
            new int[] {6, 7, 8}, // Bottom row
            new int[] {0, 3, 6}, // Left column
            new int[] {1, 4, 7}, // Middle column
            new int[] {2, 5, 8}, // Right column
            new int[] {0, 4, 8}, // Diagonal
            new int[] {2, 4, 6}  // Anti-diagonal
        };
        
        // Check each winning combination
        foreach (var combination in winningCombinations)
        {
            // Verify all indices are valid and tiles exist
            if (combination[0] < circleArray.Length && circleArray[combination[0]] != null &&
                combination[1] < circleArray.Length && circleArray[combination[1]] != null &&
                combination[2] < circleArray.Length && circleArray[combination[2]] != null)
            {
                int firstTile = circleArray[combination[0]].TileState;
                    if (firstTile != 0 && 
                        firstTile == circleArray[combination[1]].TileState && 
                        firstTile == circleArray[combination[2]].TileState)
                    {
                        // We have a winner!
                        gameState.Value = firstTile;
                        Debug.Log($"Player {firstTile} wins!");
                        ShowWinnerMessageEveryoneRpc(firstTile);
                        ActivateWinSquareEveryoneRpc(true);
                        return;
                    }
            }
        }
        
        // Check for draw
        bool boardFull = true;
        foreach (var tile in circleArray)
        {
            if (tile != null && tile.IsEmpty)
            {
                boardFull = false;
                break;
            }
        }
        
        if (boardFull)
        {
            gameState.Value = 3; // Draw
            Debug.Log("Game is a draw!");
            ActivateWinSquareEveryoneRpc(true);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void ActivateWinSquareEveryoneRpc(bool active)
    {
        if (winSquare != null)
        {
            winSquare.SetActive(active);
        }
    }
    
    [Rpc(SendTo.Everyone)]
    private void ShowWinnerMessageEveryoneRpc(int winnerPlayer)
    {
        Debug.Log($"*** WINNER! Player {winnerPlayer} wins the game! ***");
        // You can add UI text display here if you have a UI text component
        // For now, we'll just show it in the console
    }

    public void EndTurn()
    {
        if (!IsServer) return;
        
        // Debug.Log($"EndTurn called. Current turn: {currentPlayerTurn.Value}, Player count: {playerCount.Value}");
        
        // Check for win condition
        CheckWinCondition();
        
        if (gameState.Value == 0) // Game still ongoing
        {
            // Move to next player
            int oldTurn = currentPlayerTurn.Value;
            currentPlayerTurn.Value = (currentPlayerTurn.Value + 1) % playerCount.Value;
            // Debug.Log($"Turn advanced from {oldTurn} to {currentPlayerTurn.Value}");
        }
        else
        {
            // Debug.Log($"Game ended with state: {gameState.Value}");
        }
    }
    
    public void ResetGame()
    {
        if (!IsServer) return;
        
        gameState.Value = 0;
        currentPlayerTurn.Value = 0;
        
        // Reset all tiles
        if (circleArray != null)
        {
            foreach (var tile in circleArray)
            {
                if (tile != null)
                    tile.ResetTile();
            }
        }
        
        ActivateWinSquareEveryoneRpc(false);
        Debug.Log("Game reset!");
    }
    
    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }
}
