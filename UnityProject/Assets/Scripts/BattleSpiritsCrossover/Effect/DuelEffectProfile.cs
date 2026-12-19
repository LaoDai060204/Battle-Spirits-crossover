using UnityEngine;
namespace BattleSpiritsCrossover {
 public enum DuelCue { Summon, Attack, Guard, Flash, Hit, Break, Grave, Buff, Highlight, Life, Tap, Trail }
 [CreateAssetMenu(menuName="Crossover/Duel effect")]
 public sealed class DuelEffectProfile:ScriptableObject {
  public DuelCue cue;
  public Color tint=Color.cyan;
  [Range(.1f,2)] public float duration=.5f;
  [Range(8,200)] public float radius=84;
  [Range(3,36)] public int count=16;
  [Range(0,1)] public float teamBlend;
  [Range(0,1)] public float volume=.2f;
  [Range(80,1400)] public float pitch=440;
 }
}
