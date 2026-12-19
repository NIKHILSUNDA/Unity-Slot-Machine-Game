using System;
namespace NUnit.Framework {
  public class TestAttribute : Attribute {} public class SetUpAttribute : Attribute {} public class TearDownAttribute : Attribute {}
  public static class Assert {
    public static void IsTrue(bool b, string m=""){ if(!b) throw new Exception("expected true "+m); }
    public static void IsFalse(bool b, string m=""){ if(b) throw new Exception("expected false "+m); }
    public static void AreSame(object a,object b){ if(!ReferenceEquals(a,b)) throw new Exception("not same"); }
    public static void AreEqual(int a,int b){ if(a!=b) throw new Exception($"expected {a} got {b}"); }
    public static void AreEqual(float a,float b){ if(a!=b) throw new Exception($"expected {a} got {b}"); }
    public static void AreEqual(double a,double b,double d,string m=""){ if(Math.Abs(a-b)>d) throw new Exception($"expected {a} got {b} (+-{d}) {m}"); }
    public static void Greater(int a,int b){ if(!(a>b)) throw new Exception($"expected {a} > {b}"); }
  }
}
