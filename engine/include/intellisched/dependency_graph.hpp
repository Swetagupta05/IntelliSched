#pragma once

#include <string>
#include <unordered_map>
#include <vector>

namespace intellisched {

struct DependencyValidationResult {
    bool valid{true};
    std::string error_code;
    std::string error_message;
    std::vector<std::string> topological_order;
};

/**
 * @brief Directed dependency graph using adjacency lists and Kahn's algorithm.
 *
 * Edge (u -> v) means job `u` must complete before job `v` can start.
 * Complexity:
 * - Topological sort & cycle detection: O(V + E) time, O(V + E) space.
 */
class DependencyGraph {
public:
    void add_node(const std::string& id);
    void add_dependency(const std::string& job_id, const std::string& prerequisite_id);

    [[nodiscard]] DependencyValidationResult validate_and_sort() const;
    [[nodiscard]] const std::vector<std::string>& dependents_of(const std::string& id) const;
    [[nodiscard]] std::size_t node_count() const noexcept { return nodes_.size(); }

private:
    std::vector<std::string> nodes_;
    std::unordered_map<std::string, std::size_t> node_index_;
    // prerequisites_[i] = list of prerequisite IDs for node i (stored for missing-node check)
    std::vector<std::pair<std::string, std::string>> raw_dependencies_;
    std::unordered_map<std::string, std::vector<std::string>> adj_;
    static const std::vector<std::string> empty_vec_;
};

}  // namespace intellisched
