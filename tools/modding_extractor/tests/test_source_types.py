import os
import sys
import unittest
from types import SimpleNamespace

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from extractor.csharp import parse_file
from extractor.source_types import SourceTypeResolver


class SourceTypeResolverTests(unittest.TestCase):
    def setUp(self):
        self.source = """
class Item { public int type; }
class Operation { public Item item; }
class Demo {
    void Run(Operation op) {
        var localItem = new Item();
        op.item.type.ToString();
        localItem.type.ToString();
    }
}
"""
        pf = parse_file("sample.cs", self.source)
        types = pf["types"]
        by_simple = {}
        for t in types:
            by_simple.setdefault(t["name"], []).append(t)
        project = SimpleNamespace(files=[pf], types=types, by_simple=by_simple)
        self.pf = pf
        self.resolver = SourceTypeResolver(project)

    def _resolve_at(self, text, chain):
        pos = self.pf["_masked"].index(text)
        return self.resolver.resolve(self.pf, pos, chain, "member_access")

    def test_parameter_and_chained_fields(self):
        result = self._resolve_at("op.item.type", "op.item.type")
        self.assertEqual(result["simple_type"], "Item")

    def test_local_var_initialized_with_new(self):
        result = self._resolve_at("localItem.type", "localItem.type")
        self.assertEqual(result["simple_type"], "Item")


if __name__ == "__main__":
    unittest.main()
