using System;
using System.Numerics;
using System.Text;

/// <summary>
/// 암호학 4대 천왕 장난감(Toy) 구현체 통합 테스트
/// 경고: 이 코드는 수학적 원리 학습을 위한 것이며, 실제 프로덕션(보안) 환경에서 절대 사용하면 안 됩니다.
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("========== 1. 해시(Hash) 테스트 ==========");
        uint hash1 = ToyHash.Compute("apple");
        uint hash2 = ToyHash.Compute("appld");
        Console.WriteLine($"'apple'의 해시값: {hash1}");
        Console.WriteLine($"'appld'의 해시값: {hash2}");
        Console.WriteLine("-> 단 한 글자(1비트) 차이로 인해 결과값이 완전히 폭발(Avalanche Effect)합니다.\n");

        Console.WriteLine("========== 2. 디피-헬만(DH) 키 교환 ==========");
        DiffieHellmanToy.Run();
        Console.WriteLine();

        Console.WriteLine("========== 3. 동형 암호 (Homomorphic) ==========");
        HomomorphicToy.Run();
        Console.WriteLine();

        Console.WriteLine("========== 4. 격자 기반 암호 (LWE) ==========");
        LatticeLWE_Toy.Run();

        Console.WriteLine("\n테스트가 완료되었습니다. 아무 키나 누르세요...");
        Console.ReadKey();
    }
}

/// <summary>
/// 1. 해시 (Hash Function)
/// 목적: 임의의 데이터를 고정된 길이의 무작위 값으로 뭉개버림 (단방향, 역산 불가)
/// </summary>
public class ToyHash
{
    public static uint Compute(string input)
    {
        // [조건] 매직 넘버 (Offset Basis)
        // 아무 숫자(예: 0)나 쓰면 안 됨. 수학자들이 찾은 특수 소수(Prime)를 사용해야 
        // 빈 문자열이나 특정 패턴에서 해시값이 0으로 증발하는 충돌(Collision)을 막을 수 있음.
        uint hash = 0x811c9dc5;

        byte[] bytes = Encoding.UTF8.GetBytes(input);

        foreach (byte b in bytes)
        {
            // [의미] XOR 연산: 원본 데이터를 현재 해시 상태에 섞어버림 (비트 뒤집기)
            hash ^= b;

            // [조건] 혼돈과 확산 (Confusion & Diffusion)
            // 비트를 좌측으로 밀어내는 간격(1, 4, 7, 8, 24)은 임의가 아니라 
            // 비트 소실이 최소화되고 가장 골고루 퍼지도록 시뮬레이션된 간격을 사용함.
            hash += (hash << 1) + (hash << 4) + (hash << 7) + (hash << 8) + (hash << 24);
        }
        return hash;
    }
}

/// <summary>
/// 2. 디피-헬만 (Diffie-Hellman)
/// 목적: 서로 비밀번호를 주고받지 않고도, 공개된 네트워크에서 공통의 비밀키를 생성함 (이산 대수 문제)
/// </summary>
public class DiffieHellmanToy
{
    public static void Run()
    {
        // [조건] p (모듈러 소수)
        // 반드시 소수(Prime Number)여야 함. 소수가 아니면 시계 수학에서 패턴(구멍)이 생겨 해킹당함.
        BigInteger p = 23;

        // [조건] g (원시근, Primitive Root)
        // p의 원시근이어야 함. g를 거듭제곱했을 때 1부터 p-1까지의 모든 숫자가 골고루 한 번씩 나오게 하는 마법의 수.
        BigInteger g = 5;

        // --- 앨리스(Alice)의 세팅 ---
        // [조건] 개인키는 1 ~ (p-2) 사이의 예측 불가능한 진짜 난수여야 함
        BigInteger aliceSecret = 6;

        // [의미] 앨리스의 공개키 생성 (A = g^a mod p) -> 계산은 쉽지만 역산(로그)은 불가능함
        BigInteger alicePublic = BigInteger.ModPow(g, aliceSecret, p);

        // --- 밥(Bob)의 세팅 ---
        BigInteger bobSecret = 15;
        BigInteger bobPublic = BigInteger.ModPow(g, bobSecret, p);

        // --- 키 교환 및 합성 ---
        // [의미] 상대방이 준 공개키에 자신의 비밀키를 거듭제곱함
        // 수학적 법칙: (g^b)^a mod p == (g^a)^b mod p
        BigInteger aliceKey = BigInteger.ModPow(bobPublic, aliceSecret, p);
        BigInteger bobKey = BigInteger.ModPow(alicePublic, bobSecret, p);

        Console.WriteLine($"앨리스가 계산한 최종 비밀키: {aliceKey}");
        Console.WriteLine($"밥이 계산한 최종 비밀키: {bobKey}");
        if (aliceKey == bobKey) Console.WriteLine("-> 서로 비밀값을 안 알려줬는데 키가 일치합니다! (통신 성공)");
    }
}

/// <summary>
/// 3. 동형암호 (Homomorphic Encryption - RSA 기반 Toy)
/// 목적: 클라우드(서버)가 암호를 풀지 않은(Blind) 상태로 데이터를 연산하게 만듦
/// </summary>
public class HomomorphicToy
{
    public static void Run()
    {
        // [조건] n (모듈러) = p * q
        // 두 개의 거대한 소수(p, q)를 곱한 값. (여기서는 p=61, q=53을 가정하여 3233)
        // 세상에 공개되며, n을 다시 p와 q로 쪼개기 힘들다는 점이 방패가 됨.
        BigInteger n = 3233;

        // [조건] e (공개 지수)
        // (p-1)*(q-1) 값과 서로소(공약수가 1뿐인 수)여야 함. 주로 17, 65537 등 사용.
        BigInteger e = 17;

        // [조건] d (개인키 / 비밀 지수)
        // 아무 값이나 쓰면 안 됨! (e * d) mod ((p-1)*(q-1)) == 1 이 되도록 
        // 수학적(모듈러 역원)으로 정교하게 계산된 유일한 마스터키.
        BigInteger d = 2753;

        // 1. 내 컴퓨터: 숫자 3과 4를 암호화 (E(x) = x^e mod n)
        BigInteger cipher3 = BigInteger.ModPow(3, e, n);
        BigInteger cipher4 = BigInteger.ModPow(4, e, n);
        Console.WriteLine($"내 컴퓨터: 3과 4를 암호화 -> {cipher3}, {cipher4}");

        // 2. 클라우드 서버: 원본을 모른 채 암호문끼리 곱함 (동형성: E(x)*E(y) = E(x*y))
        BigInteger encryptedResult = (cipher3 * cipher4) % n;
        Console.WriteLine($"클라우드: 뭔지 모르겠지만 두 암호를 곱함 -> {encryptedResult}");

        // 3. 내 컴퓨터: 곱해진 결과물을 내 마스터키(d)로 복호화
        BigInteger decryptedResult = BigInteger.ModPow(encryptedResult, d, n);
        Console.WriteLine($"내 컴퓨터 복호화 결과: {decryptedResult}");
        Console.WriteLine("-> 기적처럼 원래 원본의 곱인 12 (3 * 4)가 나왔습니다!");
    }
}

/// <summary>
/// 4. 격자기반암호 (LWE: Learning With Errors)
/// 목적: 양자 컴퓨터의 무한한 연산력으로도 풀 수 없는, '오차가 섞인 다차원 연립방정식'을 만듦
/// </summary>
public class LatticeLWE_Toy
{
    public static void Run()
    {
        Random rand = new Random();

        // [조건] mod (모듈러 큐, q)
        // 공간의 크기를 결정하는 수. 보통 적당한 크기의 소수(Prime)를 사용.
        int mod = 97;

        // [조건] secretS (비밀 벡터 S)
        // 0 ~ (mod-1) 사이의 값을 가지는 예측 불가능한 균등 난수(Uniform Random) 배열.
        int[] secretS = { 5, 2, 8 };

        // [조건] publicA (공개 행렬 A)
        // 마찬가지로 균등 난수로 채워진 다차원 배열. 공간상에 흩뿌려진 무작위 기준점들.
        int[][] publicA = {
            new int[] { 14, 23, 88 },
            new int[] { 45, 12, 34 },
            new int[] { 76, 54, 21 }
        };

        int[] publicB = new int[3];
        Console.WriteLine("생성된 B 벡터 (A행렬 * S벡터 + 노이즈):");

        for (int i = 0; i < 3; i++)
        {
            // [조건] error (오차 / 이산 가우시안 노이즈)
            // LWE 알고리즘의 핵심. 절대 균등 난수면 안 되고, 0에 아주 가까운 작은 숫자여야 함.
            // 노이즈가 너무 크면 데이터가 파괴되고, 노이즈가 없으면 가우스 소거법으로 해킹당함.
            int error = rand.Next(-2, 3); // -2, -1, 0, 1, 2 수준의 미세한 오차

            // [의미] 행렬의 내적 연산 (A dot S)
            int dot = (publicA[i][0] * secretS[0]) +
                      (publicA[i][1] * secretS[1]) +
                      (publicA[i][2] * secretS[2]);

            // [의미] 최종 방정식 산출 (B = A*S + E mod q)
            publicB[i] = (dot + error) % mod;

            // C#의 % 연산자는 음수를 반환할 수 있으므로 양수 모듈러로 보정
            if (publicB[i] < 0) publicB[i] += mod;

            Console.WriteLine($"B[{i}] = {publicB[i]} (섞인 노이즈 값: {error})");
        }
        Console.WriteLine("-> 양자 컴퓨터는 A와 B를 보고 S를 찾으려 하지만, 미세한 노이즈(error) 때문에 수학 공식이 성립하지 않아 영원히 미로에 갇힙니다.");
    }
}