using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UIElements;

[System.Serializable]
public class Standing
{
	public int Number;
	public Texture2D Logo;
	public string Name;
	public int Wins;
	public int Draws;
	public int Loses;
	public int Points;
}

[CreateAssetMenu(fileName = "Standings", menuName = "ScriptableObjects/Standings")]
public class StandingsSO : ScriptableObject
{
	public List<Standing> Standings;
}
