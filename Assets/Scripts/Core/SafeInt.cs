using System;

/// <summary>
/// 메모리를 뒤져 고치는 프로그램이 찾거나 바꾸기 어렵게 들고 있는 정수 (점수, 하트).
/// 값은 켤 때마다 달라지는 수로 섞어 두고 확인 값을 함께 적는다. 둘이 어긋나면 밖에서 고친 것으로 본다.
/// </summary>
public struct SafeInt
{
    private static readonly int mask = Guid.NewGuid().GetHashCode() | 1;

    private int mixed, check;

    public int Value
    {
        get
        {
            if ((mixed | check) == 0) return 0;   // 아직 아무것도 넣지 않음
            int value = mixed ^ mask;
            if (check != CheckOf(value)) FairPlay.Flag("memory");
            return value;
        }
        set
        {
            mixed = value ^ mask;
            check = CheckOf(value);
        }
    }

    private static int CheckOf(int value) => unchecked((value * 1103515245 + mask) ^ (value >> 9) ^ (mask << 5));
}
