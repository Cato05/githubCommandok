	using Godot;
	using System;
	using System.Linq;
	
	/*
	RPCs:
		Call:
			RpcId(toId, nameof(functionName), functionPrameters); - Ha egy bizonyos valakinek akarjuk, hogy meghívja
			Rpc(nameof(functionName), functionParameters, excludeId); - Amennyiben az össze peer-en meg akarjuk hívni, kivéve egyet
			Muszáj lennie egy functionName functionnek a hívó oldalon is, különben kiabál a compiler.
		Create:
			[Rpc(MultiplayerApi.RpcMode.AnyPeer\Authority\NoAuthority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable\Unreliable)]
			RpcMode:
				AnyPeer - Bárki meghívhatja azt a functiont
				Authority - Csak az, akinek Authority-je van hozzá (Default: 1 azaz a szerver)
				NoAuthority - Mindenki, kivéve akinél az authority van
			
			TransferMode:
				Reliable - Biztosan megérkezik a csomag, azonban lassú
				Unreliable - Nem biztos, hogy jó sorrendben, vagy, hogy egyáltalán megérkeznek-e a package-ek. (pozíció frissítéshez mondjuk fasza)
	*/
	
	public static class GDPrint
{
	
	public static string GetTimestamp()
	{
		return DateTime.Now.ToString("dd.MM.yyyy-HH:mm:ss");
	}

	public static void Print(string message)
	{
		GD.Print($"{GetTimestamp()}: {message}");
	}

	public static void Print(int id, string message)
	{
		GD.Print($"{GetTimestamp()} - <{id}>: {message}");
	}

	public static void PrintErr(string message)
	{
		GD.PrintErr($"{GetTimestamp()}: {message}");
	}

	public static void PrintErr(int id, string message)
	{
		GD.PrintErr($"{GetTimestamp()} - <{id}>: {message}");
	}
}


	public partial class MultiplayerController : Control
	{
		[Export]
		private int _port = 8910;
		[Export]
		private string _ip = "127.0.0.1";
		[Export]
		private int _maxPlayerCount = 4;
		
		private readonly Godot.Collections.Dictionary PlayersNodeMap = new Godot.Collections.Dictionary();
		private PackedScene playerScene = GD.Load<PackedScene>("res://Scenes/Player.tscn");
		private Node3D targetNode;

		private ENetMultiplayerPeer _peer;
		
		public override void _Ready()
			{
				GDPrint.Print("Game is running");
			}
		
//Client Side
private int _playerId;
			public void onJoinPressed()
			{
				GDPrint.Print("Join pressed");
				Multiplayer.PeerConnected += clientPlayerConnected;
				Multiplayer.PeerDisconnected += clientPlayerDisconnected;
				Multiplayer.ConnectedToServer += clientConnectionSuccessful;
				Multiplayer.ConnectionFailed += clientConnectionFailed;
				ConnectToServer();
			}
			private void clientConnectionFailed()
		{
			GDPrint.Print("Connection FAILED.");
			GDPrint.Print("Could not connect to server.");
		}
		private void clientConnectionSuccessful()
		{
			GDPrint.Print("Connection SUCCESSFULL.");

			_playerId = Multiplayer.GetUniqueId();

			GDPrint.Print(_playerId, "Sending player information to server.");
			GDPrint.Print(_playerId, $"Id: {_playerId}");

			//RpcId(1, "SendPlayerInformation", _playerId);
		}
		private void clientPlayerConnected(long id)
		{
			GDPrint.Print(_playerId, $"Player <{id}> connected.");
		}
		private void clientPlayerDisconnected(long id)
		{
			GDPrint.Print(_playerId, $"Player <${id}> disconnected.");
		}
		public void ConnectToServer()
		{
			_peer = new ENetMultiplayerPeer();
			var status = _peer.CreateClient(_ip, _port);
			if (status != Error.Ok)
			{
				GDPrint.PrintErr("Creating client FAILED.");
				return;
			}

			_peer.Host.Compress(ENetConnection.CompressionMode.RangeCoder);
			Multiplayer.MultiplayerPeer = _peer;
		}
		
		
//Server side
			
			public void onServerPressed()
			{
				GDPrint.Print("Server pressed");
				GDPrint.Print(">>> MultiplayerController _Ready() called");
				GDPrint.Print("<<< START SERVER >>>");
				Multiplayer.PeerConnected += PlayerConnected;
				Multiplayer.PeerDisconnected += PlayerDisconnected;
				targetNode = GetNode<Node3D>("PlayersCollector");

				HostGame();
				this.Hide();
			}
			

			private void HostGame()
			{
				_peer = new ENetMultiplayerPeer();
				var status = _peer.CreateServer(_port, _maxPlayerCount);
				if (status != Error.Ok)
				{
					GDPrint.PrintErr("Server could not be created:");
					GDPrint.PrintErr($"Port: {_port}");
					return;
				}

			_peer.Host.Compress(ENetConnection.CompressionMode.RangeCoder);
			Multiplayer.MultiplayerPeer = _peer;
			GDPrint.Print("Server started SUCCESSFULLY.");
			GDPrint.Print("Waiting for players to connect ...");
		}

		private void PlayerConnected(long id)
		{
	
			GDPrint.Print($"Player <{id}> connected.");
			

			// A szerverhez csatlakozott peer-ek listája
			var peers = Multiplayer.GetPeers(); // Godot 4 C# API
			int connectedPlayers = peers.Count(); // FONTOS: () kell, mert metódus
			CharacterBody3D newPlayer = playerScene.Instantiate<CharacterBody3D>(); //Példányosítja a Player scene-t
			newPlayer.SetMultiplayerAuthority((int)id); //Csak az adott client fér hozzá a player scene-jéhez
			PlayersNodeMap.Add(id, newPlayer);
			targetNode.AddChild((Player)PlayersNodeMap[id]); //Hozzáadja az új játékost/client-et a "P" node-hoz (állítható)
			//RpcId(id, nameof(PrintOncePerClient));
			//Ami megoldásra vár:
			//A client input-jára reagáljon a server oldalon a player scene
			newPlayer.GlobalPosition = new Vector3(10, 1, 1); //SpawnPosition
			SendWelcomeMessage(id);
			
			if (connectedPlayers >= _maxPlayerCount)
			{
				GDPrint.Print("Max Playercount Reached");
			}
			
		}

		private void PlayerDisconnected(long id)
		{
			GDPrint.Print($"Player <{id}> disconected.");
			//Eliminálja a playerScene-t
			if(PlayersNodeMap.ContainsKey(id) && (Player)PlayersNodeMap[id] is Node playerNode){
				playerNode.QueueFree();
				PlayersNodeMap.Remove(id);
				
			}
			
		}
		private void SendWelcomeMessage(long toId)
		{
		RpcId(toId, nameof(ReceiveWelcomeMessage), "Zsolt bácsi?");
		}
		
		[Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
		public void ReceiveWelcomeMessage(string message){
			GD.Print($"Megvan az RPC főni! {message}");
		
		RpcId(1, nameof(SendClientResponse), $"Főni, itt vagyok, mint: {Multiplayer.GetUniqueId()}");
		}
		
		[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
		public void SendClientResponse(string message)
		{
			GD.Print($"Fogadva: {message}");
		}
		
}
		
