using Unity.Netcode;

public class PlayerScore : NetworkBehaviour
{
    public NetworkVariable<int> RoundWins = new NetworkVariable<int>(0);
}