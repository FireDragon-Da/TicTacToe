using UnityEngine;
using TMPro;
using Unity.Netcode;
using UnityEngine.InputSystem;

public class ClickableCircle : NetworkBehaviour
{
    [SerializeField] private TMP_Text myText;
    [SerializeField] private SpriteRenderer spriteRenderer;
    
    // TicTacToe tile state: 0 = empty, 1 = X, 2 = O
    [SerializeField] private NetworkVariable<int> tileState = new NetworkVariable<int>(0);
    public int TileState => tileState.Value;
    public bool IsEmpty => tileState.Value == 0;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Subscribe to tile state changes
        tileState.OnValueChanged += OnTileStateChanged;
        UpdateVisualState();
    }


    // Update is called once per frame
    void Update()
    {
        // Update text display
        if (myText != null)
        {
            switch (tileState.Value)
            {
                case 0:
                    myText.text = "";
                    break;
                case 1:
                    myText.text = "1";
                    break;
                case 2:
                    myText.text = "2";
                    break;
                case 3:
                    myText.text = "3";
                    break;
                case 4:
                    myText.text = "4";
                    break;
            }
        }
        
        // Check for mouse click using new Input System (backup method)
        if (UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(UnityEngine.InputSystem.Mouse.current.position.ReadValue());
            mousePos.z = 0; // For 2D
            
            // Check if click is near this tile (within 1 unit)
            float distance = Vector3.Distance(transform.position, mousePos);
            if (distance < 1f)
            {
                // Debug.Log($"*** INPUT SYSTEM CLICK DETECTED *** Distance: {distance}");
                // Debug.Log($"Tile clicked via Input System! CircleManager exists: {CircleManager.Instance != null}");
                
                // if (CircleManager.Instance != null)
                // {
                //     Debug.Log($"Is current player turn: {CircleManager.Instance.IsCurrentPlayerTurn()}");
                //     Debug.Log($"Is empty: {IsEmpty}");
                //     Debug.Log($"Current tile state: {TileState}");
                // }
                
                // Only allow clicks if it's the current player's turn and tile is empty
                if (CircleManager.Instance != null && 
                    CircleManager.Instance.IsCurrentPlayerTurn() && 
                    IsEmpty)
                {
                    // Debug.Log($"*** CLIENT {NetworkManager.Singleton.LocalClientId} ATTEMPTING TO PLACE MARK ***");
                    // Debug.Log($"*** NETWORK STATUS: IsConnectedClient={NetworkManager.Singleton.IsConnectedClient}, IsHost={NetworkManager.Singleton.IsHost}, IsClient={NetworkManager.Singleton.IsClient} ***");
                    
                    // Get the client's player mark before sending RPC
                    int clientPlayerMark = CircleManager.Instance.GetCurrentPlayerMark();
                    
                    // Send RPC with the client's player mark
                    PlaceMarkServerRpc(clientPlayerMark);
                }
                else
                {
                    // Debug.Log($"*** CLIENT {NetworkManager.Singleton.LocalClientId} CLICK IGNORED - Conditions: CircleManager={CircleManager.Instance != null}, IsMyTurn={CircleManager.Instance?.IsCurrentPlayerTurn() ?? false}, IsEmpty={IsEmpty} ***");
                }
                // else
                // {
                //     Debug.Log("Click ignored - conditions not met");
                // }
            }
        }
    }

    void OnMouseDown()
    {
        TryClientPlace();
    }

    private void TryClientPlace()
    {
        if (CircleManager.Instance == null) return;
        if (!NetworkManager.Singleton.IsConnectedClient) return;
        if (CircleManager.Instance.GameState != 0) return;          // 游戏未进行
        if (!CircleManager.Instance.IsCurrentPlayerTurn()) return;  // 不是你的回合
        if (!IsEmpty) return;

        // 客户端发起请求（服务器会重新校验与计算 mark）
        PlaceMarkServerRpc(0); // 参数已无意义，服务器忽略
    }

    [Rpc(SendTo.Server)]
    private void PlaceMarkServerRpc(int ignoredClientPlayerMark, RpcParams rpcParams = default)
    {
        if (CircleManager.Instance == null) return;
        if (!IsEmpty) return;
        if (CircleManager.Instance.GameState != 0) return;

        // 发送者真实 clientId
        ulong senderId = rpcParams.Receive.SenderClientId;

        // 当前应下子的玩家（0-based 转 1-based）
        int expectedPlayerNumber = CircleManager.Instance.PlayerTurn + 1;

        // 通过 clientId 推导（与你现有 CircleManager 的逻辑一致）
        int senderPlayerNumber = (int)(senderId % 1000000) + 1;

        // 验证：是否轮到该玩家
        if (senderPlayerNumber != expectedPlayerNumber)
        {
            return; // 非法/过期点击
        }

        // 服务器赋值（忽略客户端传来的 mark）
        tileState.Value = senderPlayerNumber;

        // 推进回合 & 可能触发胜负检测
        CircleManager.Instance.EndTurn();
    }

    private void OnTileStateChanged(int previousValue, int newValue)
    {
        UpdateVisualState();
    }
    
    private void UpdateVisualState()
    {
        if (spriteRenderer != null)
        {
            switch (tileState.Value)
            {
                case 0: // Empty
                    spriteRenderer.color = Color.white;
                    break;
                case 1: // Player 1 (RED)
                    spriteRenderer.color = Color.red;
                    break;
                case 2: // Player 2 (BLUE)
                    spriteRenderer.color = Color.blue;
                    break;
                case 3: // Player 3 (GREEN)
                    spriteRenderer.color = Color.yellow;
                    break;
                case 4: // Player 4 (YELLOW)
                    spriteRenderer.color = Color.orange;
                    break;
            }
        }
    }
    
    public void ResetTile()
    {
        if (IsServer)
        {
            tileState.Value = 0;
        }
    }
}
