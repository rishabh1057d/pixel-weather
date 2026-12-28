import Foundation

/// The rules of the line, with the cases of tests/FactsTest.cs: swiftc -parse-as-library Shared/Facts.swift tools/FactsTest.swift
@main
struct FactsTest {
    static var bad: Int32 = 0
    static func line(_ want: String, _ sky: String, _ hour: Double, _ temp: Double, _ feels: Double, _ clock24: Bool, _ sunset: Bool) {
        let all = sky.map { c -> Facts.Sky in Facts.Sky(code: c == "r" ? 61 : c == "t" ? 95 : c == "s" ? 73 : c == "f" ? 45 : 0) }
        let got = Facts.line(all, hour: hour, sun: [7.2, 17.47, 31.2, 41.47], temp: temp, feels: feels, fahrenheit: false, clock24: clock24, sunset: sunset)
        if got != want { bad += 1 }
        print((got == want ? "ok    " : "WRONG ") + got + (got == want ? "" : " | wanted " + want))
    }
    static func main() {
        let c = String(repeating: ".", count: 48)
        line("Rain at 4 pm", "................rr..............................", 10.2, 20, 20, false, false)
        line("Rain at 16:00", "................rr..............................", 10.2, 20, 20, true, false)
        line("Rain at 2 am", "..........................rr....................", 22, 20, 20, false, false)
        line("Rain till noon", ".......rrrrr....................................", 9, 20, 20, false, false)
        line("Storm at 1 pm", ".............t..................................", 9, 20, 20, false, false)
        line("Fog till 9 am", "fffffffff.......................................", 3, 12, 12, false, false)
        line("Fog at 5 am", ".....ffff.......................................", 1, 12, 9, false, false)
        line("Sunrise 7:12", c, 6, 12, 5, false, false)
        line("Feels like 9\u{00b0}", c, 11, 13, 9, false, false)
        line("Sunset 5:28", c, 11, 13, 12, false, false)
        line("", c, 16.5, 13, 12, false, true)
        line("Feels like 9\u{00b0}", c, 16.5, 13, 9, false, true)
        line("Sunrise 7:12", c, 21, 13, .nan, false, false)
        // The codes at which one kind of weather ends and the next begins.
        for (code, want) in [(3, Facts.Sky.other), (45, .fog), (48, .fog), (51, .rain), (67, .rain), (71, .snow), (77, .snow), (80, .rain), (82, .rain), (85, .snow), (86, .snow), (95, .storm), (99, .storm)]
        where Facts.Sky(code: code) != want { bad += 1; print("WRONG code \(code)") }
        print(bad == 0 ? "PASS" : "FAIL: \(bad)")
        exit(bad)
    }
}
