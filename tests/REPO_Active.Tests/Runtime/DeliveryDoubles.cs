using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class PhysGrabber : UnityEngine.Object
{
    public PlayerAvatar playerAvatar = null!;
}

internal sealed class PhysGrabObject : UnityEngine.Object
{
    public bool dead;
    public bool MissingCartApi { get; set; }
    private PhysGrabCart _cart = null!;
    public PhysGrabCart physGrabCart
    {
        get => MissingCartApi ? throw new MissingFieldException("test cart") : _cart;
        set => _cart = value;
    }
    public readonly Transform transform = new Transform();
    public readonly List<PhysGrabber> playerGrabbing = new List<PhysGrabber>();
}

internal sealed class PhysGrabCart : UnityEngine.Object
{
    public bool isSmallCart;
    public bool isActiveAndEnabled = true;
    public readonly List<PhysGrabObject> itemsInCart = new List<PhysGrabObject>();
}

internal sealed class PlayerDeathHead : UnityEngine.Object
{
    public PhysGrabObject physGrabObject = null!;
    public bool triggered;
}

internal sealed class SurplusValuable { }

internal sealed class ValuableObject : UnityEngine.Object
{
    public bool discovered = true;
    public bool committedToExtraction;
    public bool dollarValueSet = true;
    public float dollarValueCurrent;
    public bool isActiveAndEnabled = true;
    public readonly PhysGrabObject physGrabObject = new PhysGrabObject();
    public Transform transform => physGrabObject.transform;
    public bool IsBag;
    public bool TryGetComponent<T>(out T component)
    {
        component = default!;
        return IsBag && typeof(T) == typeof(SurplusValuable);
    }
}

internal sealed class ValuableDirector : UnityEngine.Object
{
    public static ValuableDirector instance = null!;
    public readonly List<ValuableObject> valuableList = new List<ValuableObject>();
}
