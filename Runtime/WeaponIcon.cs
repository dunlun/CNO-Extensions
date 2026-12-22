using UnityEngine;
using UnityEngine.UI;

namespace CnoExtensions
{
    internal static class WeaponIcon
    {
        public static void Refresh(Image image, WeaponStation station)
        {
            if (!image) return;
            Sprite sprite = station == null || station.Cargo || station.WeaponInfo == null
                ? null : station.WeaponInfo.weaponIcon;
            if (image.sprite != sprite) image.sprite = sprite;
            image.preserveAspect = true;
            image.enabled = sprite != null;
        }
    }
}
