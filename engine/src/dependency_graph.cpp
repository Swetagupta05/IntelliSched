#include "intellisched/dependency_graph.hpp"
#include <queue>
#include <unordered_set>

namespace intellisched {

const std::vector<std::string> DependencyGraph::empty_vec_{};

void DependencyGraph::add_node(const std::string& id) {
    if (node_index_.find(id) == node_index_.end()) {
        node_index_[id] = nodes_.size();
        nodes_.push_back(id);
        adj_[id] = {};
    }
}

void DependencyGraph::add_dependency(const std::string& job_id, const std::string& prerequisite_id) {
    raw_dependencies_.emplace_back(job_id, prerequisite_id);
    adj_[prerequisite_id].push_back(job_id);
}

const std::vector<std::string>& DependencyGraph::dependents_of(const std::string& id) const {
    auto it = adj_.find(id);
    return it != adj_.end() ? it->second : empty_vec_;
}

DependencyValidationResult DependencyGraph::validate_and_sort() const {
    DependencyValidationResult result;

    std::unordered_map<std::string, std::size_t> in_degree;
    std::unordered_map<std::string, std::vector<std::string>> graph;
    for (const auto& node : nodes_) {
        in_degree[node] = 0;
        graph[node] = {};
    }

    std::unordered_set<std::string> seen_edges;
    for (const auto& [job_id, prereq_id] : raw_dependencies_) {
        if (node_index_.find(job_id) == node_index_.end()) {
            result.valid = false;
            result.error_code = "INVALID_JOB_REFERENCE";
            result.error_message = "Dependency references unknown job: " + job_id;
            return result;
        }
        if (node_index_.find(prereq_id) == node_index_.end()) {
            result.valid = false;
            result.error_code = "MISSING_DEPENDENCY";
            result.error_message = "Job '" + job_id + "' depends on unknown job '" + prereq_id + "'";
            return result;
        }
        if (job_id == prereq_id) {
            result.valid = false;
            result.error_code = "SELF_DEPENDENCY";
            result.error_message = "Job '" + job_id + "' cannot depend on itself";
            return result;
        }

        const std::string edge_key = prereq_id + "->" + job_id;
        if (seen_edges.insert(edge_key).second) {
            graph[prereq_id].push_back(job_id);
            in_degree[job_id]++;
        }
    }

    // Kahn's algorithm: O(V + E)
    std::queue<std::string> ready;
    for (const auto& node : nodes_) {
        if (in_degree[node] == 0) {
            ready.push(node);
        }
    }

    while (!ready.empty()) {
        std::string current = std::move(ready.front());
        ready.pop();
        result.topological_order.push_back(current);

        for (const auto& dependent : graph[current]) {
            if (--in_degree[dependent] == 0) {
                ready.push(dependent);
            }
        }
    }

    if (result.topological_order.size() != nodes_.size()) {
        result.valid = false;
        result.error_code = "DEPENDENCY_CYCLE";
        result.error_message = "Cyclic dependency detected among jobs";
        result.topological_order.clear();
        return result;
    }

    result.valid = true;
    return result;
}

}  // namespace intellisched
