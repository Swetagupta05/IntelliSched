#include "intellisched/dependency_graph.hpp"
#include <gtest/gtest.h>

using intellisched::DependencyGraph;

TEST(DependencyGraphTest, TopologicalSortValidDag) {
    DependencyGraph g;
    g.add_node("A");
    g.add_node("B");
    g.add_node("C");
    g.add_dependency("B", "A");
    g.add_dependency("C", "B");

    const auto res = g.validate_and_sort();
    EXPECT_TRUE(res.valid);
    EXPECT_EQ(res.topological_order, (std::vector<std::string>{"A", "B", "C"}));
    EXPECT_EQ(g.dependents_of("A"), (std::vector<std::string>{"B"}));
}

TEST(DependencyGraphTest, DetectsCycle) {
    DependencyGraph g;
    g.add_node("A");
    g.add_node("B");
    g.add_dependency("A", "B");
    g.add_dependency("B", "A");

    const auto res = g.validate_and_sort();
    EXPECT_FALSE(res.valid);
    EXPECT_EQ(res.error_code, "DEPENDENCY_CYCLE");
}

TEST(DependencyGraphTest, DetectsMissingAndSelfDependency) {
    DependencyGraph missing;
    missing.add_node("A");
    missing.add_dependency("A", "UNKNOWN");
    EXPECT_FALSE(missing.validate_and_sort().valid);
    EXPECT_EQ(missing.validate_and_sort().error_code, "MISSING_DEPENDENCY");

    DependencyGraph self;
    self.add_node("A");
    self.add_dependency("A", "A");
    EXPECT_FALSE(self.validate_and_sort().valid);
    EXPECT_EQ(self.validate_and_sort().error_code, "SELF_DEPENDENCY");
}
