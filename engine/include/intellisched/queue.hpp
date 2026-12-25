#pragma once

#include <cstddef>
#include <stdexcept>
#include <utility>
#include <vector>

namespace intellisched {

/**
 * @brief Circular buffer FIFO queue with dynamic resizing.
 *
 * Complexity:
 * - enqueue(): Amortized O(1), worst-case O(n) on capacity doubling
 * - dequeue(): O(1)
 * - front():   O(1)
 * - Space:     O(n)
 */
template <typename T>
class RingQueue {
public:
    explicit RingQueue(std::size_t initial_capacity = 16)
        : buffer_(initial_capacity > 0 ? initial_capacity : 16) {}

    void enqueue(const T& value) {
        ensure_capacity();
        buffer_[tail_] = value;
        tail_ = (tail_ + 1) % buffer_.size();
        ++count_;
    }

    void enqueue(T&& value) {
        ensure_capacity();
        buffer_[tail_] = std::move(value);
        tail_ = (tail_ + 1) % buffer_.size();
        ++count_;
    }

    T dequeue() {
        if (count_ == 0) {
            throw std::out_of_range("RingQueue::dequeue() called on empty queue");
        }
        T item = std::move(buffer_[head_]);
        head_ = (head_ + 1) % buffer_.size();
        --count_;
        return item;
    }

    [[nodiscard]] const T& front() const {
        if (count_ == 0) {
            throw std::out_of_range("RingQueue::front() called on empty queue");
        }
        return buffer_[head_];
    }

    [[nodiscard]] bool empty() const noexcept { return count_ == 0; }
    [[nodiscard]] std::size_t size() const noexcept { return count_; }

private:
    std::vector<T> buffer_;
    std::size_t head_{0};
    std::size_t tail_{0};
    std::size_t count_{0};

    void ensure_capacity() {
        if (count_ < buffer_.size()) {
            return;
        }
        std::vector<T> next(buffer_.size() * 2);
        for (std::size_t i = 0; i < count_; ++i) {
            next[i] = std::move(buffer_[(head_ + i) % buffer_.size()]);
        }
        buffer_ = std::move(next);
        head_ = 0;
        tail_ = count_;
    }
};

}  // namespace intellisched
