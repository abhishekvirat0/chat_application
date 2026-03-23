<template>
  <div class="app-container">
    <header class="app-header">
      <h1><span class="lock-icon">🔒</span> SecureChat</h1>
      <div v-if="isConnected" class="user-status">
        <span class="status-indicator online"></span> 
        {{ currentUsername }}
      </div>
    </header>

    <main class="chat-wrapper">
      <div v-if="!isConnected" class="login-screen">
        <div class="login-card">
          <h2>Welcome</h2>
          <p>Join the E2E encrypted real-time chat.</p>
          <input v-model="usernameInput" placeholder="Enter your username" @keyup.enter="connect" />
          <button @click="connect" :disabled="!usernameInput.trim() || connecting">
            {{ connecting ? 'Connecting...' : 'Join Secure Chat' }}
          </button>
        </div>
      </div>

      <div v-else class="chat-interface">
        <aside class="sidebar">
          <h3>Online Users</h3>
          <ul v-if="users.length > 0">
            <li v-for="user in users" :key="user.id" 
                @click="selectUser(user)" 
                :class="{ active: selectedUser?.id === user.id }">
              <span class="status-indicator online"></span>
              {{ user.id }}
            </li>
          </ul>
          <p v-else class="empty-state" style="padding: 1rem; color: #94a3b8; font-size: 0.875rem;">No other users online.</p>
        </aside>

        <section class="chat-area" v-if="selectedUser">
          <div class="chat-header">
            <h3>{{ selectedUser.id }}</h3>
            <span v-if="isTyping" class="typing-indicator">typing...</span>
          </div>

          <div class="messages" ref="messagesContainer">
            <div v-for="(msg, idx) in currentMessages" :key="idx"
                 class="message"
                 :class="msg.senderId === currentUsername ? 'sent' : 'received'">
              <div class="bubble" :class="{ 'error-bubble': msg.error }">
                <p>{{ msg.text }}</p>
                <span class="time">{{ msg.time }}</span>
              </div>
            </div>
            <div v-if="currentMessages.length === 0" class="empty-state" style="text-align: center; color: #94a3b8; margin-top: auto; margin-bottom: auto;">
              Start an encrypted conversation with {{ selectedUser.id }}
            </div>
          </div>

          <div class="input-area">
            <input v-model="messageInput" 
                   placeholder="Type an encrypted message..." 
                   @keyup.enter="sendMessage"
                   @input="notifyTyping" />
            <button @click="sendMessage" :disabled="!messageInput.trim()">Send</button>
          </div>
        </section>

        <section class="chat-area empty-area" v-else>
          <div class="empty-content">
            <h2><span class="lock-icon">🔒</span></h2>
            <p>Select a user to start an end-to-end encrypted chat.</p>
            <p class="crypto-note">Messages are encrypted in your browser.</p>
          </div>
        </section>
      </div>
    </main>
  </div>
</template>

<script setup>
import { ref, computed, nextTick } from 'vue';
import { chatService } from './services/chatService.js';

const connecting = ref(false);
const isConnected = ref(false);
const currentUsername = ref('');
const usernameInput = ref('');
const users = ref([]);
const selectedUser = ref(null);
const messageInput = ref('');
const typingTimers = ref({});
const isTyping = ref(false);

const chatHistory = ref({}); 

const currentMessages = computed(() => {
  if (!selectedUser.value) return [];
  return chatHistory.value[selectedUser.value.id] || [];
});

const messagesContainer = ref(null);

const scrollToBottom = async () => {
  await nextTick();
  if (messagesContainer.value) {
    messagesContainer.value.scrollTop = messagesContainer.value.scrollHeight;
  }
};

const connect = async () => {
  const name = usernameInput.value.trim();
  if (!name) return;
  
  try {
    connecting.value = true;
    currentUsername.value = name;
    
    chatService.onPresence((userId, isOnline) => {
      const existing = users.value.find(u => u.id === userId);
      if (isOnline) {
        if (!existing) users.value.push({ id: userId, isOnline: true });
      } else {
        users.value = users.value.filter(u => u.id !== userId);
        if (selectedUser.value?.id === userId) {
          selectedUser.value = null;
        }
      }
    });

    chatService.onMessage((senderId, decryptedText) => {
      if (!chatHistory.value[senderId]) chatHistory.value[senderId] = [];
      const isError = decryptedText.includes('⚠️');
      chatHistory.value[senderId].push({
        senderId,
        text: decryptedText,
        time: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
        error: isError
      });

      if (selectedUser.value?.id === senderId) {
        isTyping.value = false;
        scrollToBottom();
      }
    });

    chatService.onTyping((senderId) => {
      if (selectedUser.value?.id === senderId) {
        isTyping.value = true;
        if (typingTimers.value[senderId]) clearTimeout(typingTimers.value[senderId]);
        typingTimers.value[senderId] = setTimeout(() => {
          isTyping.value = false;
        }, 2000);
      }
    });

    await chatService.connect(name);
    isConnected.value = true;
  } catch (err) {
    console.error("Connection failed:", err);
    alert("Connection failed. Is the server running?");
  } finally {
    connecting.value = false;
  }
};

const selectUser = (user) => {
  selectedUser.value = user;
  if (!chatHistory.value[user.id]) {
    chatHistory.value[user.id] = [];
  }
  isTyping.value = false;
  scrollToBottom();
};

const typingDebounce = ref(null);
const notifyTyping = () => {
  if (!selectedUser.value) return;
  if (!typingDebounce.value) {
    chatService.sendTyping(selectedUser.value.id);
    typingDebounce.value = setTimeout(() => {
      typingDebounce.value = null;
    }, 1500);
  }
};

const sendMessage = async () => {
  if (!messageInput.value.trim() || !selectedUser.value) return;
  
  const text = messageInput.value.trim();
  const toUserId = selectedUser.value.id;
  messageInput.value = '';

  if (!chatHistory.value[toUserId]) chatHistory.value[toUserId] = [];
  
  chatHistory.value[toUserId].push({
    senderId: currentUsername.value,
    text,
    time: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
  });
  scrollToBottom();

  try {
    await chatService.sendChatMessage(toUserId, text);
  } catch (err) {
    console.error("Send failed:", err);
    chatHistory.value[toUserId].push({
      senderId: currentUsername.value,
      text: "⚠️ Failed to encrypt/send message",
      time: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
      error: true
    });
  }
};
</script>
