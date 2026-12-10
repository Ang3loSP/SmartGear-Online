// ============================================================================
// SmartGear Online — Storefront Chat Drawer (SignalR)
// Opens/closes the slide-over support chat drawer and wires it to /chathub.
// Preserves ChatHub functionality; standalone /Chat page keeps its own inline JS.
// ============================================================================
(function () {
    'use strict';

    // ---------- DOM elements ----------
    var toggleBtn = document.getElementById('chatToggleBtn');
    var closeBtn = document.getElementById('chatCloseBtn');
    var backdrop = document.getElementById('chatDrawer');
    var panel = document.querySelector('.chat-drawer-panel');
    var messagesEl = document.getElementById('drawerChatMessages');
    var input = document.getElementById('drawerMessageInput');
    var sendBtn = document.getElementById('drawerSendBtn');

    if (!toggleBtn || !backdrop || !messagesEl || !input || !sendBtn) return;

    // ---------- Toggle drawer ----------
    function openDrawer() {
        backdrop.classList.add('open');
        toggleBtn.setAttribute('aria-expanded', 'true');
        backdrop.setAttribute('aria-hidden', 'false');
        input.focus();
        if (!connectionStarted) {
            startConnection();
        }
    }

    function closeDrawer() {
        backdrop.classList.remove('open');
        toggleBtn.setAttribute('aria-expanded', 'false');
        backdrop.setAttribute('aria-hidden', 'true');
    }

    toggleBtn.addEventListener('click', openDrawer);
    closeBtn.addEventListener('click', closeDrawer);

    // Clicking backdrop closes drawer
    backdrop.addEventListener('click', function (e) {
        if (e.target === backdrop) closeDrawer();
    });

    // Escape closes drawer
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && backdrop.classList.contains('open')) closeDrawer();
    });

    // ---------- SignalR ----------
    var connection = null;
    var connectionStarted = false;
    var currentUserId = document.querySelector('meta[name="current-user-id"]')?.content || null;

    function appendMessage(msg) {
        if (!messagesEl) return;
        var wrapper = document.createElement('div');
        wrapper.className = 'chat-message';
        if (msg.isPrivate || msg.isAdmin) wrapper.classList.add('is-special');
        var isSelf = msg.userId === currentUserId;

        var header = document.createElement('div');
        header.className = 'msg-header';

        var name = document.createElement('span');
        name.className = 'msg-user';
        if (msg.isAdmin) name.classList.add('admin');
        name.textContent = msg.userName + (msg.isPrivate ? ' (private)' : '');

        var time = document.createElement('span');
        time.className = 'msg-time';
        time.textContent = msg.timestamp || '';

        header.appendChild(name);
        header.appendChild(time);

        var body = document.createElement('div');
        body.className = 'msg-body';
        body.textContent = msg.message;

        wrapper.appendChild(header);
        wrapper.appendChild(body);
        messagesEl.appendChild(wrapper);
        messagesEl.scrollTop = messagesEl.scrollHeight;
    }

    function appendSystemMessage(text) {
        if (!messagesEl) return;
        var el = document.createElement('div');
        el.className = 'system-message';
        el.textContent = text;
        messagesEl.appendChild(el);
        messagesEl.scrollTop = messagesEl.scrollHeight;
    }

    function startConnection() {
        if (connectionStarted) return;
        connection = new signalR.HubConnectionBuilder()
            .withUrl('/chathub')
            .configureLogging(signalR.LogLevel.Warning)
            .withAutomaticReconnect()
            .build();

        connection.on('ReceiveMessage', appendMessage);
        connection.on('ReceiveMessageHistory', messages => {
            if (!messages || !messages.length) return;
            messages.forEach(appendMessage);
            messagesEl.scrollTop = messagesEl.scrollHeight;
        });
        connection.on('ReceivePrivateMessage', appendMessage);
        connection.on('PrivateMessageSent', appendMessage);
        connection.on('UserConnected', function (data) {
            appendSystemMessage(data.userName + ' has joined the chat');
        });
        connection.on('UserDisconnected', function (data) {
            appendSystemMessage(data.userName + ' has left the chat');
        });
        connection.on('ErrorMessage', appendSystemMessage);

        connection.onreconnecting(function () {
            appendSystemMessage('Reconnecting...');
        });
        connection.onreconnected(function () {
            appendSystemMessage('Reconnected.');
        });
        connection.onclose(function () {
            appendSystemMessage('Disconnected.');
        });

        connection.start()
            .then(function () {
                connectionStarted = true;
                appendSystemMessage('Connected to live support. Welcome to SmartGear!');
            })
            .catch(function (err) {
                console.error('SignalR connection failed:', err);
                appendSystemMessage('Unable to connect to chat. Please try again later.');
            });
    }

    // ---------- Sending ----------
    function sendMessage() {
        if (!connectionStarted || !connection) return;
        var text = input.value.trim();
        if (!text) return;
        connection.invoke('SendMessage', text).catch(function (err) {
            console.error(err);
            appendSystemMessage('Failed to send message.');
        });
        input.value = '';
        input.focus();
    }

    sendBtn.addEventListener('click', sendMessage);
    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });
})();
