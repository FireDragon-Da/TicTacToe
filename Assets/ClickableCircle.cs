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
        // Debug.Log("*** ONMOUSEDOWN CALLED ***");
        // Debug.Log($"Tile clicked! CircleManager exists: {CircleManager.Instance != null}");
        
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
            // Debug.Log($"*** CLIENT {NetworkManager.Singleton.LocalClientId} ATTEMPTING TO PLACE MARK (OnMouseDown) ***");
            
            // Get the client's player mark before sending RPC
            int clientPlayerMark = CircleManager.Instance.GetCurrentPlayerMark();
            
            // Send RPC with the client's player mark
            PlaceMarkServerRpc(clientPlayerMark);
        }
        else
        {
            // Debug.Log($"*** CLIENT {NetworkManager.Singleton.LocalClientId} CLICK IGNORED (OnMouseDown) - Conditions: CircleManager={CircleManager.Instance != null}, IsMyTurn={CircleManager.Instance?.IsCurrentPlayerTurn() ?? false}, IsEmpty={IsEmpty} ***");
        }
        // else
        // {
        //     Debug.Log("Click ignored - conditions not met");
        // }
    }
    

    [Rpc(SendTo.Server)]
    private void PlaceMarkServerRpc(int clientPlayerMark)
    {
        // Debug.Log($"*** PLACING MARK SERVER RPC CALLED ON SERVER - Client: {NetworkManager.Singleton.LocalClientId} ***");
        if (IsEmpty && CircleManager.Instance != null)
        {
            // Use the client's player mark that was passed in
            // Debug.Log($"*** PLACING MARK {clientPlayerMark} ON TILE ***");
            tileState.Value = clientPlayerMark;
            
            // End turn
            // Debug.Log("Calling EndTurn()");
            CircleManager.Instance.EndTurn();
        }
        else
        {
            // Debug.Log($"*** CANNOT PLACE MARK - IsEmpty: {IsEmpty}, CircleManager exists: {CircleManager.Instance != null} ***");
        }
    }
    
    
    private void OnTileStateChanged(int previousValue, int newValue)
    {
        // Debug.Log($"*** TILE STATE CHANGED: {previousValue} → {newValue} ***");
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
