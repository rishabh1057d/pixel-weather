// What the C++ made from src/*.cs needs of C#: arrays that are handles, and its maths. See tools/port.py.
#pragma once
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <initializer_list>
#include <memory>
#include <string>
#include <type_traits>
#include <vector>

typedef unsigned char byte;

/// An array as in C#: copying it copies the handle, not what is in it.
template <class T> struct Arr {
    std::shared_ptr<T[]> keep;
    T* p = nullptr;
    int Length = 0;
    Arr() {}
    explicit Arr(int n) : keep(new T[n > 0 ? n : 1]()), p(keep.get()), Length(n) {}
    Arr(std::initializer_list<T> l) : Arr((int)l.size()) { std::copy(l.begin(), l.end(), p); }
    T& operator[](int i) const { return p[i]; }
    T* begin() const { return p; }
    T* end() const { return p + Length; }
};
/// A list as in C#, a handle too.
template <class T> struct List {
    std::shared_ptr<std::vector<T>> v = std::make_shared<std::vector<T>>();
    void Add(const T& x) const { v->push_back(x); }
    int Count() const { return (int)v->size(); }
    T& operator[](int i) const { return (*v)[i]; }
    auto begin() const { return v->begin(); }
    auto end() const { return v->end(); }
    Arr<T> ToArray() const { Arr<T> a(Count()); std::copy(begin(), end(), a.p); return a; }
};

struct Math {
    static constexpr double PI = 3.14159265358979323846;
    template <class A, class B> static std::common_type_t<A, B> Min(A a, B b) { typedef std::common_type_t<A, B> C; return (C)b < (C)a ? (C)b : (C)a; }
    template <class A, class B> static std::common_type_t<A, B> Max(A a, B b) { typedef std::common_type_t<A, B> C; return (C)a < (C)b ? (C)b : (C)a; }
    template <class A> static A Abs(A a) { return a < 0 ? -a : a; }
    static double Floor(double a) { return std::floor(a); }
    static double Ceiling(double a) { return std::ceil(a); }
    static double Sqrt(double a) { return std::sqrt(a); }
    static double Sin(double a) { return std::sin(a); }
    static double Cos(double a) { return std::cos(a); }
    static double Exp(double a) { return std::exp(a); }
    static double Pow(double a, double b) { return std::pow(a, b); }
    static double Atan2(double a, double b) { return std::atan2(a, b); }
};
inline double Mod(double a, double b) { return std::fmod(a, b); }
inline std::string Two(int n) { return (n < 10 ? "0" : "") + std::to_string(n); }
template <class T> void Copy(const Arr<T>& a, const Arr<T>& b, int n) { std::copy(a.p, a.p + n, b.p); }
