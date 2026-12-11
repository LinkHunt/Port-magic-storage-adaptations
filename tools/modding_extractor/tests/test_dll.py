import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
sys.path.insert(0, os.path.dirname(__file__))
from make_test_dll import build
from extractor.dll import analyze_dll

r = analyze_dll(build(), "Test.dll")
assert r["assembly"] == {"name": "TestAsm", "version": "1.2.3.4", "culture": "neutral"}, r["assembly"]
assert r["target_framework"] == ".NETStandard,Version=v2.1", r["target_framework"]
assert r["referenced_assemblies"][0]["name"] == "mscorlib"
t = r["public_types"][0]
assert t["name"] == "My.Ns.Foo" and t["base_type"] == "System.Object", t
assert t["public_methods"][0]["name"] == "DoIt" and t["public_methods"][0]["param_count"] == 1
assert t["public_fields"][0]["name"] == "Count"
assert t["public_properties"][0] == {"name": "Level", "getter": True, "setter": False}
assert any(m["member"] == ".ctor" and m["type"].endswith("TargetFrameworkAttribute") for m in r["referenced_members"])
print("test_dll OK")
