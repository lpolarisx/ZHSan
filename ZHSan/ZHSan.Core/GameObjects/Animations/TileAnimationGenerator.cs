using GameEnums;
using GameManager;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace GameObjects.Animations;

public class TileAnimationGenerator
{
    public Dictionary<int, TileAnimation> TileAnimations = new Dictionary<int, TileAnimation>();

    public TileAnimationGenerator()
    {
    }

    public TileAnimation AddTileAnimation(TileAnimationKind kind, Point position, bool looping)
    {
        TileAnimation animation = new TileAnimation();
        animation.Kind = kind;
        animation.Looping = looping;
        animation.Position = position;
        int hashCode = animation.GetHashCode();
        if (!this.TileAnimations.ContainsKey(hashCode))
        {
            if (Session.Current.Scenario.GameCommonData.AllTileAnimations.TryGetValue((int)kind, out var linkedAnimation))
            {
                animation.LinkedAnimation = linkedAnimation;
            }

            animation.Drawing = true;
            animation.currentFrameIndex = 0;
            animation.currentStayIndex = 0;
            this.TileAnimations.Add(hashCode, animation);
            return animation;
        }
        return null;
    }

    public void Clear()
    {
        this.TileAnimations.Clear();
    }

    private readonly List<int> finishedKeys = new List<int>();

    public void ClearFinishedAnimation()
    {
        if (this.TileAnimations.Count == 0) return;

        finishedKeys.Clear();
        foreach (var pair in this.TileAnimations)
        {
            if (!pair.Value.Drawing)
            {
                finishedKeys.Add(pair.Key);
            }
        }
        for (int i = 0; i < finishedKeys.Count; i++)
        {
            this.TileAnimations.Remove(finishedKeys[i]);
        }
    }

    public bool HasTileAnimation(TileAnimationKind kind, Point position, bool looping)
    {
        TileAnimation animation = new TileAnimation();
        animation.Kind = kind;
        animation.Looping = looping;
        animation.Position = position;
        return this.TileAnimations.ContainsKey(animation.GetHashCode());
    }

    public void RemoveTileAnimation(TileAnimationKind kind, Point position, bool looping)
    {
        TileAnimation animation = new TileAnimation();
        animation.Kind = kind;
        animation.Looping = looping;
        animation.Position = position;
        this.TileAnimations.Remove(animation.GetHashCode());
    }
}