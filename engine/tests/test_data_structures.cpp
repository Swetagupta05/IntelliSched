#include "intellisched/binary_heap.hpp"
#include "intellisched/queue.hpp"
#include <gtest/gtest.h>
#include <vector>

using intellisched::BinaryHeap;
using intellisched::RingQueue;

TEST(BinaryHeapTest, MinHeapOrderAndHeapify) {
    BinaryHeap<int> heap(std::vector<int>{9, 3, 7, 1, 5, 2});
    EXPECT_EQ(heap.size(), 6u);
    EXPECT_EQ(heap.top(), 1);

    std::vector<int> popped;
    while (!heap.empty()) {
        popped.push_back(heap.pop());
    }
    EXPECT_EQ(popped, (std::vector<int>{1, 2, 3, 5, 7, 9}));
}

TEST(BinaryHeapTest, EmptyThrowsOnPopAndTop) {
    BinaryHeap<int> heap;
    EXPECT_TRUE(heap.empty());
    EXPECT_THROW(heap.top(), std::out_of_range);
    EXPECT_THROW((void)heap.pop(), std::out_of_range);
}

TEST(RingQueueTest, FifoOrderAndDynamicResize) {
    RingQueue<int> q(2);
    for (int i = 1; i <= 20; ++i) {
        q.enqueue(i);
    }
    EXPECT_EQ(q.size(), 20u);
    for (int i = 1; i <= 20; ++i) {
        EXPECT_EQ(q.front(), i);
        EXPECT_EQ(q.dequeue(), i);
    }
    EXPECT_TRUE(q.empty());
    EXPECT_THROW((void)q.dequeue(), std::out_of_range);
}
