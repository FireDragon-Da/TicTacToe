using UnityEngine;
using TMPro;
using Unity.Netcode;
using UnityEngine.InputSystem;

public class ClickableCircle : NetworkBehaviour
{
    [SerializeField] private TMP_Text myText;

   // [SerializeField] private int circleNumber;
   [SerializeField] private NetworkVariable<int> circleNumber = new NetworkVariable<int>(0);
    public int CircleNumber => circleNumber.Value;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        myText.text = circleNumber.Value.ToString();
    }

    void OnMouseDown()
    {
        if (CircleManager.Instance.PlayerTurn == (int)NetworkManager.Singleton.LocalClientId)
        {
            AddToCircleNumberServerRpc();
        }
    }

    [Rpc(SendTo.Server)]
    private void AddToCircleNumberServerRpc()
    {
        circleNumber.Value += 1;
        if (circleNumber.Value > 3) circleNumber.Value = 0;
        CircleManager.Instance.EndTurn();
    }
}
