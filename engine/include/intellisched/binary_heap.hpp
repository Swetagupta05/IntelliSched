#pragma once

#include <cstddef>
#include <functional>
#include <stdexcept>
#include <utility>
#include <vector>

namespace intellisched {

/**
 * @brief Binary heap supporting custom comparator (min-heap by default via std::less).
 *
 * Complexity:
 * - push(): O(log n) worst-case
 * - pop():  O(log n) worst-case
 * - top():  O(1)
 * - heapify(vector): O(n) via Floyd's bottom-up construction
 * - Space: O(n)
 */
template <typename T, typename Compare = std::less<T>>
class BinaryHeap {
public:
    BinaryHeap() = default;

    explicit BinaryHeap(Compare comp) : comp_(std::move(comp)) {}

    explicit BinaryHeap(std::vector<T> items, Compare comp = Compare{})
        : data_(std::move(items)), comp_(std::move(comp)) {
        heapify();
    }

    void push(const T& value) {
        data_.push_back(value);
        sift_up(data_.size() - 1);
    }

    void push(T&& value) {
        data_.push_back(std::move(value));
        sift_up(data_.size() - 1);
    }

    T pop() {
        if (data_.empty()) {
            throw std::out_of_range("BinaryHeap::pop() called on empty heap");
        }
        T result = std::move(data_.front());
        if (data_.size() > 1) {
            data_.front() = std::move(data_.back());
            data_.pop_back();
            sift_down(0);
        } else {
            data_.pop_back();
        }
        return result;
    }

    [[nodiscard]] const T& top() const {
        if (data_.empty()) {
            throw std::out_of_range("BinaryHeap::top() called on empty heap");
        }
        return data_.front();
    }

    [[nodiscard]] bool empty() const noexcept { return data_.empty(); }
    [[nodiscard]] std::size_t size() const noexcept { return data_.size(); }

    void clear() noexcept { data_.clear(); }

private:
    std::vector<T> data_;
    Compare comp_{};

    void heapify() {
        if (data_.size() <= 1) {
            return;
        }
        for (std::size_t i = data_.size() / 2; i > 0; --i) {
            sift_down(i - 1);
        }
    }

    void sift_up(std::size_t idx) {
        while (idx > 0) {
            std::size_t parent = (idx - 1) / 2;
            if (comp_(data_[idx], data_[parent])) {
                std::swap(data_[idx], data_[parent]);
                idx = parent;
            } else {
                break;
            }
        }
    }

    void sift_down(std::size_t idx) {
        const std::size_t n = data_.size();
        while (true) {
            std::size_t best = idx;
            const std::size_t left = 2 * idx + 1;
            const std::size_t right = 2 * idx + 2;

            if (left < n && comp_(data_[left], data_[best])) {
                best = left;
            }
            if (right < n && comp_(data_[right], data_[best])) {
                best = right;
            }
            if (best == idx) {
                break;
            }
            std::swap(data_[idx], data_[best]);
            idx = best;
        }
    }
};

}  // namespace intellisched
